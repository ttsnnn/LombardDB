using LombardDB;
using LombardDB.Models;
using Rotativa;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;

namespace LombardDB.Controllers
{
    public class CategoriesController : Controller
    {
        private LombardDB2Entities db = new LombardDB2Entities();

        // GET: Categories
        public ActionResult Index(string searchItem, int? categoryFilter, string specialQuery)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            var categoriesQuery = db.Categories.AsQueryable();

            if (specialQuery == "cheap_items")
            {
                // 8.2. Вивести всі застави з ціною до 5000 грн
                var cheapItems = db.Pawns
                    .Include(p => p.Categories)
                    .Where(p => p.LoanAmount <= 5000)
                    .ToList();

                ViewBag.SpecialResult = cheapItems;
                ViewBag.QueryTitle = "Застави з сумою позики до 5000 грн";

                var catIds = cheapItems.Select(p => p.CategoryID).Distinct().ToList();

                if (catIds != null && catIds.Any())
                {
                    categoriesQuery = categoriesQuery.Where(c => catIds.Contains(c.CategoryID));
                }
            }

            if (specialQuery == "jewelry")
            {
                // 8.3. Вивести опис та суму комісії для всіх товарів категорії "Ювелірні вироби"
                var jewelry = db.Pawns
                    .Include(p => p.Categories)
                    .Where(p => p.Categories.CategoryName.Contains("Ювелір"))
                    .ToList();

                ViewBag.JewelryData = jewelry;
                categoriesQuery = categoriesQuery.Where(c => c.CategoryName.Contains("Ювелір"));
            }

            if (!string.IsNullOrEmpty(searchItem))
            {
                // 8.1. Знайти категорію за описом товару (наприклад, "iPhone" -> "Техніка").
                // 7.2. При пошуку назви товару показується термін.
                var categoryIdsFromPawns = db.Pawns
                    .Where(p => p.ItemDescription.Contains(searchItem))
                    .Select(p => p.CategoryID)
                    .Distinct()
                    .ToList();

                categoriesQuery = categoriesQuery.Where(c => categoryIdsFromPawns.Contains(c.CategoryID));
                ViewBag.SearchTerm = searchItem;
            }

            ViewBag.CategoryCounts = db.Pawns
                .GroupBy(p => p.CategoryID)
                .ToDictionary(g => g.Key, g => g.Count());

            // 6.2. Вивести назву категорії, де середня сума позики є найвищою
            var avgLoans = db.Pawns
                .GroupBy(p => p.CategoryID)
                .Select(g => new {
                    CategoryID = g.Key,
                    AvgAmount = g.Average(p => (double?)p.LoanAmount) ?? 0
                })
                .OrderByDescending(x => x.AvgAmount)
                .FirstOrDefault();

            if (avgLoans != null)
            {
                var bestCategory = db.Categories.Find(avgLoans.CategoryID);
                ViewBag.BestCategory = bestCategory?.CategoryName ?? "Невизначено";
                ViewBag.MaxAvg = avgLoans.AvgAmount;
            }
            else
            {
                ViewBag.BestCategory = "Немає даних";
                ViewBag.MaxAvg = 0;
            }

            return View(categoriesQuery.ToList());
        }

        // GET: Categories/Details/5
        public ActionResult Details(int? id)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Categories categories = db.Categories.Find(id);
            if (categories == null)
            {
                return HttpNotFound();
            }
            return View(categories);
        }

        // GET: Categories/Create
        public ActionResult Create()
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");
            return View();
        }

        // POST: Categories/Create
        // Чтобы защититься от атак чрезмерной передачи данных, включите определенные свойства, для которых следует установить привязку. Дополнительные 
        // сведения см. в разделе https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "CategoryID,CategoryName,Description")] Categories categories)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                db.Categories.Add(categories);
                db.SaveChanges();
                RecordLog("Додано категорію", categories.CategoryName);
                return RedirectToAction("Index");
            }

            return View(categories);
        }

        // GET: Categories/Edit/5
        public ActionResult Edit(int? id)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Categories categories = db.Categories.Find(id);
            if (categories == null)
            {
                return HttpNotFound();
            }
            return View(categories);
        }

        // POST: Categories/Edit/5
        // Чтобы защититься от атак чрезмерной передачи данных, включите определенные свойства, для которых следует установить привязку. Дополнительные 
        // сведения см. в разделе https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "CategoryID,CategoryName,Description")] Categories categories)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                db.Entry(categories).State = EntityState.Modified;
                db.SaveChanges();
                RecordLog("Змінено категорію", categories.CategoryName);
                return RedirectToAction("Index");
            }
            return View(categories);
        }

        // GET: Categories/Delete/5
        public ActionResult Delete(int? id)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Categories categories = db.Categories.Find(id);
            if (categories == null)
            {
                return HttpNotFound();
            }
            return View(categories);
        }

        // POST: Categories/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            Categories categories = db.Categories.Find(id);
            try
            {
                db.Categories.Remove(categories);
                db.SaveChanges();
                RecordLog("Видалено категорію", categories.CategoryName);
                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                ViewBag.ErrorMessage = "Ця категорія не може бути видалена, бо в ній ще рахуються товари (застави). Спочатку видаліть товари!";
                return View("Delete", categories);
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
            if (Session["UserRole"] == null)
                return false;

            var role = (UserRole)Session["UserRole"];

            return role == UserRole.Admin || role == UserRole.Cashier;
        }

        public ActionResult ExportToPdf()
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            var categories = db.Categories.ToList();

            ViewBag.CategoryCounts = db.Categories
                .Select(c => new { c.CategoryID, Count = db.Pawns.Count(p => p.CategoryID == c.CategoryID) })
                .ToDictionary(x => x.CategoryID, x => x.Count);

            return new ViewAsPdf("CategoriesReportPdf", categories)
            {
                FileName = "Categories_Report.pdf",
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