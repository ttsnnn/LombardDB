using LombardDB;
using LombardDB.Models;
using System;
using System.Drawing;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace LombardDB.Controllers
{
    public class AccountController : Controller
    {
        private LombardDB2Entities db = new LombardDB2Entities();

        public ActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string login, string password)
        {
            var user = db.Employes.FirstOrDefault(u => u.Login == login && u.Password == password);            

            if (user != null)
            {
                Session["UserName"] = user.PIP;
                Session["UserLogin"] = user.Login;

                if (user.Position == "Менеджер" || user.Position == "Адмін")
                {
                    Session["UserRole"] = UserRole.Admin;
                }
                else if (user.Position == "Касир")
                {
                    Session["UserRole"] = UserRole.Cashier;
                }
                else
                {
                    Session["UserRole"] = UserRole.Appraiser;
                }

                Session["PeriodStart"] = new DateTime(DateTime.Now.Year, 1, 1);
                Session["PeriodEnd"] = new DateTime(DateTime.Now.Year, 12, 31);

                return RedirectToAction("Index", "Home");
            }

            ViewBag.ErrorMessage = "Невірний логін або пароль!";
            return View();
        }

        public ActionResult Logout()
        {
            Session.Clear();
            return RedirectToAction("Login");
        }

        public ActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register([Bind(Include = "PIP,Position,Login,Password")] Employes employee)
        {
            if (ModelState.IsValid)
            {
                if (db.Employes.Any(e => e.Login == employee.Login))
                {
                    ViewBag.ErrorMessage = "Користувач з таким логіном вже існує!";
                    return View(employee);
                }

                try
                {
                    db.Employes.Add(employee);
                    db.SaveChanges();

                    return RedirectToAction("Login");
                }
                catch (Exception ex)
                {
                    ViewBag.ErrorMessage = ex.InnerException?.InnerException?.Message ?? ex.Message;
                    return View(employee);
                }
            }

            return View(employee);
        }
    }
}