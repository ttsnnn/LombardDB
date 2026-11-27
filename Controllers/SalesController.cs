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
    public class SalesController : Controller
    {
        private LombardDB2Entities db = new LombardDB2Entities();

        // GET: Sales
        public ActionResult Index()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            DateTime start = Session["PeriodStart"] != null ? (DateTime)Session["PeriodStart"] : new DateTime(2026, 1, 1);
            DateTime end = Session["PeriodEnd"] != null ? (DateTime)Session["PeriodEnd"] : new DateTime(2026, 12, 31);

            // 5.2. Фінансовий звіт по продажах: Назва товару, ПІБ продавця, ціна продажу.
            // 7.1. Порівняти суму оцінки та ціну фактичного продажу (через зв'язок Sales -> Pawns).
            var sales = db.Sales
                .Include(s => s.Employes)
                .Include(s => s.Pawns)
                .Include(s => s.Pawns.Categories)
                .ToList();

            // 5.1. Порахувати загальний прибуток як суму всіх комісій за весь час.
            ViewBag.TotalCommission = db.Payments.Sum(p => (decimal?)p.Amount) ?? 0;

            // 6.1. Визначити найбільш прибуткову категорію (де сума продажів найбільша).
            var topCategory = sales
                .GroupBy(s => s.Pawns.Categories.CategoryName)
                .Select(g => new { Name = g.Key, Total = g.Sum(s => s.SalePrice) })
                .OrderByDescending(x => x.Total)
                .FirstOrDefault();

            ViewBag.BestCategory = topCategory != null ? topCategory.Name : "Немає даних";
            ViewBag.BestCategorySum = topCategory != null ? topCategory.Total : 0;

            return View(sales);
        }

        // GET: Sales/Details/5
        public ActionResult Details(int? id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Sales sales = db.Sales.Find(id);
            if (sales == null)
            {
                return HttpNotFound();
            }
            return View(sales);
        }

        // GET: Sales/Create
        public ActionResult Create()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            ViewBag.EmployeeID = new SelectList(db.Employes, "EmployeeID", "PIP");
            ViewBag.PawnID = new SelectList(db.Pawns, "PawnID", "ItemDescription");
            return View();
        }

        // POST: Sales/Create
        // Чтобы защититься от атак чрезмерной передачи данных, включите определенные свойства, для которых следует установить привязку. Дополнительные 
        // сведения см. в разделе https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "SaleID,PawnID,EmployeeID,SaleDate,SalePrice,BuyerInfo")] Sales sales)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                db.Sales.Add(sales);
                db.SaveChanges();
                RecordLog("Додано продаж", $"Застава ID: {sales.PawnID}, сума: {sales.SalePrice}");
                return RedirectToAction("Index");
            }

            ViewBag.EmployeeID = new SelectList(db.Employes, "EmployeeID", "PIP", sales.EmployeeID);
            ViewBag.PawnID = new SelectList(db.Pawns, "PawnID", "ItemDescription", sales.PawnID);
            return View(sales);
        }

        // GET: Sales/Edit/5
        public ActionResult Edit(int? id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Sales sales = db.Sales.Find(id);
            if (sales == null)
            {
                return HttpNotFound();
            }
            ViewBag.EmployeeID = new SelectList(db.Employes, "EmployeeID", "PIP", sales.EmployeeID);
            ViewBag.PawnID = new SelectList(db.Pawns, "PawnID", "ItemDescription", sales.PawnID);
            return View(sales);
        }

        // POST: Sales/Edit/5
        // Чтобы защититься от атак чрезмерной передачи данных, включите определенные свойства, для которых следует установить привязку. Дополнительные 
        // сведения см. в разделе https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "SaleID,PawnID,EmployeeID,SaleDate,SalePrice,BuyerInfo")] Sales sales)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                db.Entry(sales).State = EntityState.Modified;
                db.SaveChanges();
                RecordLog("Змінено продаж", $"ID: {sales.SaleID}");
                return RedirectToAction("Index");
            }
            ViewBag.EmployeeID = new SelectList(db.Employes, "EmployeeID", "PIP", sales.EmployeeID);
            ViewBag.PawnID = new SelectList(db.Pawns, "PawnID", "ItemDescription", sales.PawnID);
            return View(sales);
        }

        // GET: Sales/Delete/5
        public ActionResult Delete(int? id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Sales sales = db.Sales.Find(id);
            if (sales == null)
            {
                return HttpNotFound();
            }
            return View(sales);
        }

        // POST: Sales/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            Sales sales = db.Sales.Find(id);
            try
            {
                db.Sales.Remove(sales);
                db.SaveChanges();
                RecordLog("Видалено продаж", $"ID: {id}");
                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                ViewBag.ErrorMessage = "Не вдалося видалити запис про продаж.";
                return View("Delete", sales);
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

        public ActionResult ExportSalesPdf()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var sales = db.Sales
                .Include(s => s.Employes)
                .Include(s => s.Pawns)
                .Include(s => s.Pawns.Categories) 
                .ToList();

            return new Rotativa.ViewAsPdf("SalesReportPdf", sales)
            {
                FileName = "Sales_Report_" + DateTime.Now.ToString("yyyyMMdd") + ".pdf"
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
