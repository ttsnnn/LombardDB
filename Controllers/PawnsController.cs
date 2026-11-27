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
    public class PawnsController : Controller
    {
        private LombardDB2Entities db = new LombardDB2Entities();

        // GET: Pawns
        public ActionResult Index(string filter, string searchItem)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            DateTime start = Session["PeriodStart"] != null ? (DateTime)Session["PeriodStart"] : new DateTime(2026, 1, 1);
            DateTime end = Session["PeriodEnd"] != null ? (DateTime)Session["PeriodEnd"] : new DateTime(2026, 12, 31);

            var pawns = db.Pawns.Include(p => p.Categories).Include(p => p.Clients).Include(p => p.Employes).AsQueryable();
            DateTime today = DateTime.Today;

            switch (filter)
            {
                // 2.1. Вивести всі активні застави, де дата повернення — поточний тиждень
                case "current_week":
                    DateTime startOfWeek = today.AddDays(-(int)today.DayOfWeek + (int)DayOfWeek.Monday);
                    DateTime endOfWeek = startOfWeek.AddDays(7);
                    pawns = pawns.Where(p => p.DateOut >= startOfWeek && p.DateOut <= endOfWeek);
                    ViewBag.Message = "Застави з викупом на цьому тижні";
                    break;

                // 3.2. Вивести список клієнтів, які мають більше 2-х активних застав
                case "heavy_clients":
                    var heavyClientIds = db.Pawns.GroupBy(p => p.ClientID).Where(g => g.Count() > 2).Select(g => g.Key).ToList();
                    pawns = pawns.Where(p => heavyClientIds.Contains(p.ClientID));
                    ViewBag.Message = "Клієнти з більше ніж 2-ма заставами";
                    break;

                // 2.3. Вивести список застав, сума позики яких перевищує 10 000 грн
                case "high_value":
                    pawns = pawns.Where(p => p.LoanAmount > 10000);
                    ViewBag.Message = "Товари з сумою позики понад 10 000 грн";
                    break;

                // 2.4. Список застав, прийнятих за сьогодні
                case "today_in":
                    pawns = pawns.Where(p => DbFunctions.TruncateTime(p.DateIn) == today);
                    ViewBag.Message = "Застави, оформлені сьогодні: " + today.ToShortDateString();
                    break;

                // 3.3. Вивести список прострочених застав (дата повернення минула)
                case "overdue":
                    pawns = pawns.Where(p => p.DateOut < today);
                    ViewBag.Message = "Список прострочених застав (термін викупу минув)";
                    break;
            }

            // 3.1. Порахувати загальну суму виданих позик за поточний місяць
            // 9.2.Вивести всі застави за певною категорією, термін яких спливає в цьому місяці.
            var currentMonth = today.Month;
            var currentYear = today.Year;
            ViewBag.TotalLoanMonth = db.Pawns
                .Where(p => p.DateIn.Month == currentMonth && p.DateIn.Year == currentYear)
                .Sum(p => (decimal?)p.LoanAmount) ?? 0;

            return View(pawns.ToList());
        }

        // GET: Pawns/Details/5
        public ActionResult Details(int? id)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Pawns pawns = db.Pawns.Find(id);
            if (pawns == null)
            {
                return HttpNotFound();
            }
            return View(pawns);
        }

        // GET: Pawns/Create
        public ActionResult Create()
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            ViewBag.CategoryID = new SelectList(db.Categories, "CategoryID", "CategoryName");
            ViewBag.ClientID = new SelectList(db.Clients, "ClientID", "FirstName");
            ViewBag.EmployeeID = new SelectList(db.Employes, "EmployeeID", "PIP");
            return View();
        }

        // POST: Pawns/Create
        // Чтобы защититься от атак чрезмерной передачи данных, включите определенные свойства, для которых следует установить привязку. Дополнительные 
        // сведения см. в разделе https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "PawnID,ClientID,CategoryID,EmployeeID,ItemDescription,DateIn,DateOut,LoanAmount,Comission")] Pawns pawns)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                db.Pawns.Add(pawns);
                db.SaveChanges();
                RecordLog("Додано заставу", $"ID: {pawns.PawnID}, {pawns.ItemDescription}");
                return RedirectToAction("Index");
            }

            ViewBag.CategoryID = new SelectList(db.Categories, "CategoryID", "CategoryName", pawns.CategoryID);
            ViewBag.ClientID = new SelectList(db.Clients, "ClientID", "FirstName", pawns.ClientID);
            ViewBag.EmployeeID = new SelectList(db.Employes, "EmployeeID", "PIP", pawns.EmployeeID);
            return View(pawns);
        }

        // GET: Pawns/Edit/5
        public ActionResult Edit(int? id)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Pawns pawns = db.Pawns.Find(id);
            if (pawns == null)
            {
                return HttpNotFound();
            }
            ViewBag.CategoryID = new SelectList(db.Categories, "CategoryID", "CategoryName", pawns.CategoryID);
            ViewBag.ClientID = new SelectList(db.Clients, "ClientID", "FirstName", pawns.ClientID);
            ViewBag.EmployeeID = new SelectList(db.Employes, "EmployeeID", "PIP", pawns.EmployeeID);
            return View(pawns);
        }

        // POST: Pawns/Edit/5
        // Чтобы защититься от атак чрезмерной передачи данных, включите определенные свойства, для которых следует установить привязку. Дополнительные 
        // сведения см. в разделе https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "PawnID,ClientID,CategoryID,EmployeeID,ItemDescription,DateIn,DateOut,LoanAmount,Comission")] Pawns pawns)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                db.Entry(pawns).State = EntityState.Modified;
                db.SaveChanges();
                RecordLog("Змінено заставу", $"ID: {pawns.PawnID}, {pawns.ItemDescription}");
                return RedirectToAction("Index");
            }
            ViewBag.CategoryID = new SelectList(db.Categories, "CategoryID", "CategoryName", pawns.CategoryID);
            ViewBag.ClientID = new SelectList(db.Clients, "ClientID", "FirstName", pawns.ClientID);
            ViewBag.EmployeeID = new SelectList(db.Employes, "EmployeeID", "PIP", pawns.EmployeeID);
            return View(pawns);
        }

        // GET: Pawns/Delete/5
        public ActionResult Delete(int? id)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Pawns pawns = db.Pawns.Find(id);
            if (pawns == null)
            {
                return HttpNotFound();
            }
            return View(pawns);
        }

        // POST: Pawns/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            Pawns pawns = db.Pawns.Find(id);
            try
            {
                db.Pawns.Remove(pawns);
                db.SaveChanges();
                RecordLog("Видалено заставу", $"ID: {id}, {pawns.ItemDescription}");
                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                ViewBag.ErrorMessage = "Не вдалося видалити заставу. Переконайтеся, що для неї немає зареєстрованих виплат або активних записів про продаж.";
                return View("Delete", pawns);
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

        private bool IsAuthorized()
        {
            var role = Session["UserRole"] != null
                ? (UserRole)Session["UserRole"]
                : (UserRole?)null;
            return role == LombardDB.Models.UserRole.Admin || role == LombardDB.Models.UserRole.Appraiser;
        }

        public ActionResult ExportPawnsPdf(string filter)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            var pawns = db.Pawns.Include(p => p.Categories).Include(p => p.Clients).AsQueryable();
            DateTime today = DateTime.Today;

            switch (filter)
            {
                case "current_week":
                    DateTime startOfWeek = today.AddDays(-(int)today.DayOfWeek + (int)DayOfWeek.Monday);
                    DateTime endOfWeek = startOfWeek.AddDays(7);
                    pawns = pawns.Where(p => p.DateOut >= startOfWeek && p.DateOut <= endOfWeek);
                    break;
                case "overdue":
                    pawns = pawns.Where(p => p.DateOut < today);
                    break;
                case "high_value":
                    pawns = pawns.Where(p => p.LoanAmount > 10000);
                    break;
            }

            return new Rotativa.ViewAsPdf("PawnsReportPdf", pawns.ToList())
            {
                FileName = "PawnReport_" + DateTime.Now.ToString("yyyyMMdd") + ".pdf",
                PageSize = Rotativa.Options.Size.A4,
                CustomSwitches = "--print-media-type"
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
