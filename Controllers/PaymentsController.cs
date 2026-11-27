using LombardDB.Models;
using System;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace LombardDB.Controllers
{
    public class PaymentsController : Controller
    {
        private LombardDB2Entities db = new LombardDB2Entities();

        // GET: Payments
        public ActionResult Index(int? filterPawnId)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            DateTime start = Session["PeriodStart"] != null ? (DateTime)Session["PeriodStart"] : new DateTime(2026, 1, 1);
            DateTime end = Session["PeriodEnd"] != null ? (DateTime)Session["PeriodEnd"] : new DateTime(2026, 12, 31);

            var paymentsQuery = db.Payments
                .Include(p => p.Pawns)
                .Include(p => p.Pawns.Clients)
                .Include(p => p.Pawns.Categories)
                .Include(p => p.Pawns.Employes)
                .AsQueryable();

            if (filterPawnId.HasValue)
            {
                paymentsQuery = paymentsQuery.Where(p => p.PawnID == filterPawnId);
                ViewBag.CurrentPawn = db.Pawns.Find(filterPawnId)?.ItemDescription;
            }

            // 5.5 Загальна сума всіх виплат
            ViewBag.TotalAmount = db.Payments.Sum(p => (decimal?)p.Amount) ?? 0;

            // 5.6 Кількість виплат за сьогодні
            DateTime today = DateTime.Today;
            ViewBag.TodayCount = db.Payments
                .Where(p => DbFunctions.TruncateTime(p.PaymentDate) == today)
                .Count();

            // 5.3. Сумарна комісія за сьогодні
            ViewBag.TodayCommission = db.Payments
                .Where(p => DbFunctions.TruncateTime(p.PaymentDate) == today)
                .Sum(p => (decimal?)p.Amount) ?? 0;

            // 5.4. Список оплат (Фільтрацію за місяць краще винести в окремий метод або зробити опціональною)
            // Якщо хочеш бачити ВСІ записи, залиш просто .ToList()
            var payments = paymentsQuery.OrderByDescending(p => p.PaymentDate).ToList();

            ViewBag.PawnID = new SelectList(db.Pawns, "PawnID", "ItemDescription");
            return View(payments);
        }

        // GET: Payments/Details/5
        public ActionResult Details(int? id)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Payments payments = db.Payments.Find(id);
            if (payments == null)
            {
                return HttpNotFound();
            }
            return View(payments);
        }

        // GET: Payments/Create
        public ActionResult Create()
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            ViewBag.PawnID = new SelectList(db.Pawns, "PawnID", "ItemDescription");
            return View();
        }

        // POST: Payments/Create
        // Чтобы защититься от атак чрезмерной передачи данных, включите определенные свойства, для которых следует установить привязку. Дополнительные 
        // сведения см. в разделе https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "PaymentID,PawnID,PaymentDate,Amount,PaymentType")] Payments payments)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                db.Payments.Add(payments);
                db.SaveChanges();
                RecordLog("Додано виплату", $"Застава ID: {payments.PawnID}, сума: {payments.Amount}");
                return RedirectToAction("Index");
            }

            ViewBag.PawnID = new SelectList(db.Pawns, "PawnID", "ItemDescription", payments.PawnID);
            return View(payments);
        }

        // GET: Payments/Edit/5
        public ActionResult Edit(int? id)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Payments payments = db.Payments.Find(id);
            if (payments == null)
            {
                return HttpNotFound();
            }
            ViewBag.PawnID = new SelectList(db.Pawns, "PawnID", "ItemDescription", payments.PawnID);
            return View(payments);
        }

        // POST: Payments/Edit/5
        // Чтобы защититься от атак чрезмерной передачи данных, включите определенные свойства, для которых следует установить привязку. Дополнительные 
        // сведения см. в разделе https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "PaymentID,PawnID,PaymentDate,Amount,PaymentType")] Payments payments)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                db.Entry(payments).State = EntityState.Modified;
                db.SaveChanges();
                RecordLog("Змінено виплату", $"ID: {payments.PaymentID}");
                return RedirectToAction("Index");
            }
            ViewBag.PawnID = new SelectList(db.Pawns, "PawnID", "ItemDescription", payments.PawnID);
            return View(payments);
        }

        // GET: Payments/Delete/5
        public ActionResult Delete(int? id)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Payments payments = db.Payments.Find(id);
            if (payments == null)
            {
                return HttpNotFound();
            }
            return View(payments);
        }

        // POST: Payments/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            Payments payments = db.Payments.Find(id);
            try
            {
                db.Payments.Remove(payments);
                db.SaveChanges();
                RecordLog("Видалено виплату", $"ID: {id}");
                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                ViewBag.ErrorMessage = "Сталася помилка при видаленні виплати. Спробуйте пізніше.";
                return View("Delete", payments);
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
            return role == LombardDB.Models.UserRole.Admin || role == LombardDB.Models.UserRole.Cashier;
        }

        public ActionResult ExportPaymentsPdf()
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            var payments = db.Payments
                .Include(p => p.Pawns)
                .Include(p => p.Pawns.Clients)
                .Include(p => p.Pawns.Categories)
                .OrderByDescending(p => p.PaymentDate)
                .ToList();

            return new Rotativa.ViewAsPdf("PaymentsReportPdf", payments)
            {
                FileName = "FinancialReport_" + DateTime.Today.ToString("MM_yyyy") + ".pdf"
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
