using LombardDB;
using LombardDB.Models;
using Rotativa;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;

namespace LombardDB.Controllers
{
    public class EmployesController : Controller
    {
        private LombardDB2Entities db = new LombardDB2Entities();

        // GET: Employes
        public ActionResult Index(string positionFilter)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var employeesQuery = db.Employes.AsQueryable();

            // 4.3. Вивести логіни та посади всіх співробітників категорії "Оцінювач".
            if (!String.IsNullOrEmpty(positionFilter))
            {
                employeesQuery = employeesQuery.Where(e => e.Position == positionFilter);
                ViewBag.CurrentFilter = positionFilter;
            }

            var employees = employeesQuery.ToList();

            // 4.1. Список усіх співробітників та кількість оформлених ними застав.
            // 2.2. Список застав, виданих конкретним співробітником за ID.
            ViewBag.PawnCounts = db.Pawns
                .GroupBy(p => p.EmployeeID)
                .ToDictionary(g => g.Key, g => g.Count());

            // 4.2. Рейтинг співробітників за сумою проданих товарів із вітрини.
            ViewBag.SalesSums = db.Sales
                .GroupBy(s => s.EmployeeID)
                .ToDictionary(g => g.Key, g => g.Sum(s => (decimal?)s.SalePrice) ?? 0);

            ViewBag.SalesCounts = db.Sales
                .GroupBy(s => s.EmployeeID)
                .ToDictionary(g => g.Key, g => g.Count());

            return View(employees);
        }

        // GET: Employes/EmployeePawns/5
        public ActionResult EmployeePawns(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var employee = db.Employes.Find(id);
            if (employee == null) return HttpNotFound();

            var pawns = db.Pawns.Where(p => p.EmployeeID == id)
                                .Include(p => p.Clients)
                                .Include(p => p.Categories)
                                .ToList();

            ViewBag.EmployeeName = employee.PIP;
            return View(pawns);
        }

        // GET: Employes/Details/5
        public ActionResult Details(int? id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Employes employes = db.Employes.Find(id);
            if (employes == null)
            {
                return HttpNotFound();
            }
            return View(employes);
        }

        // GET: Employes/Create
        public ActionResult Create()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");
            return View();
        }

        // POST: Employes/Create
        // Чтобы защититься от атак чрезмерной передачи данных, включите определенные свойства, для которых следует установить привязку. Дополнительные 
        // сведения см. в разделе https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "EmployeeID,PIP,Position,Login,Password")] Employes employes)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                db.Employes.Add(employes);
                db.SaveChanges();
                RecordLog("Додано співробітника", $"{employes.PIP}, {employes.Position}");
                return RedirectToAction("Index");
            }

            return View(employes);
        }

        // GET: Employes/Edit/5
        public ActionResult Edit(int? id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Employes employes = db.Employes.Find(id);
            if (employes == null)
            {
                return HttpNotFound();
            }
            return View(employes);
        }

        // POST: Employes/Edit/5
        // Чтобы защититься от атак чрезмерной передачи данных, включите определенные свойства, для которых следует установить привязку. Дополнительные 
        // сведения см. в разделе https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "EmployeeID,PIP,Position,Login,Password")] Employes employes)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                db.Entry(employes).State = EntityState.Modified;
                db.SaveChanges();
                RecordLog("Змінено співробітника", $"{employes.PIP}, {employes.Position}");
                return RedirectToAction("Index");
            }
            return View(employes);
        }

        // GET: Employes/Delete/5
        public ActionResult Delete(int? id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Employes employes = db.Employes.Find(id);
            if (employes == null)
            {
                return HttpNotFound();
            }
            return View(employes);
        }

        // POST: Employes/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            Employes employes = db.Employes.Find(id);
            try
            {
                db.Employes.Remove(employes);
                db.SaveChanges();
                RecordLog("Видалено співробітника", $"{employes.PIP}");
                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                ViewBag.ErrorMessage = "Цього співробітника не можна видалити, оскільки він фігурує в операціях застави або продажу!";
                return View("Delete", employes);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }

        private bool IsAdmin()
        {
            var role = Session["UserRole"] != null
                ? (UserRole)Session["UserRole"]
                : (UserRole?)null;
            return role == LombardDB.Models.UserRole.Admin;
        }

        public ActionResult PerformanceReport()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var employees = db.Employes.ToList();

            ViewBag.SalesSums = db.Sales
                .GroupBy(s => s.EmployeeID)
                .ToDictionary(g => g.Key, g => g.Sum(s => (decimal?)s.SalePrice) ?? 0);

            return new ViewAsPdf("EmployeePerformancePdf", employees)
            {
                FileName = "Staff_Performance.pdf"
            };
        }

        private void RecordLog(string action, string details = "")
        {
            try
            {
                var log = new UserLogs
                {
                    UserLogin = Session["UserLogin"]?.ToString() ?? "Unknown",
                    Action = action,
                    Timestamp = DateTime.Now,
                    Details = details
                };
                db.UserLogs.Add(log);
                db.SaveChanges();
            }
            catch { }
        }
    }
}
