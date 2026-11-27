using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace LombardDB.Controllers
{
    public class HomeController : Controller
    {
        LombardDB2Entities db = new LombardDB2Entities();

        public ActionResult Index()
        {
            var data = db.Clients.ToList();

            if (Session["UserRole"] == null)
            {
                return RedirectToAction("Login", "Account");
            }
            return View();
        }
    }
}