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
    public class ClientsController : Controller
    {
        private LombardDB2Entities db = new LombardDB2Entities();

        // GET: Clients
        public ActionResult Index(string searchString, string passportQuery, bool? currentYearOnly, string sortOrder, int? pawnID, int? clientPaymentsID)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account"); 

            var clients = db.Clients.AsQueryable();

            if (pawnID.HasValue)
            {
                // 9.3. Вивести ПІБ клієнта та опис предмета для застави за конкретним ID
                var pawnInfo = db.Pawns
                    .Where(p => p.PawnID == pawnID.Value)
                    .Select(p => new {
                        FullName = p.Clients.LastName + " " + p.Clients.FirstName + " " + p.Clients.MiddleName,
                        Description = p.ItemDescription
                    })
                    .FirstOrDefault();

                if (pawnInfo != null)
                {
                    ViewBag.PawnSearchResult = $"Знайдено (ID {pawnID}): Клієнт — {pawnInfo.FullName}, Предмет — {pawnInfo.Description}";
                }
                else
                {
                    ViewBag.PawnSearchResult = "Заставу з таким ID не знайдено.";
                }
            }

            if (clientPaymentsID.HasValue)
            {
                // 9.1. Вивести історію всіх виплат для конкретної застави (PawnID)
                // 9.4. Вивести типи платежів (Готівка/Карткою) та суми для конкретного клієнта.
                var payments = db.Payments
                    .Where(p => p.Pawns.ClientID == clientPaymentsID.Value)
                    .Include(p => p.Pawns) 
                    .ToList();

                ViewBag.ClientPayments = payments;

                var selectedClient = db.Clients.Find(clientPaymentsID.Value);
                ViewBag.SelectedClientName = selectedClient != null
                    ? selectedClient.LastName + " " + selectedClient.FirstName
                    : "невідомого клієнта";
            }

            // 1.2. Знайти номер паспорта клієнта за його прізвищем.
            if (!String.IsNullOrEmpty(searchString))
            {
                clients = clients.Where(s => s.LastName.Contains(searchString));
            }

            // 1.4. Знайти клієнта за номером паспорта.
            if (!String.IsNullOrEmpty(passportQuery))
            {
                clients = clients.Where(s => s.PassportNumber.Contains(passportQuery));
            }

            // 1.3. Вивести ПІБ та номер паспорта клієнтів, які зверталися до ломбарду в поточному році.
            if (currentYearOnly == true)
            {
                int currentYear = DateTime.Now.Year;
                clients = clients.Where(c => db.Pawns.Any(p => p.ClientID == c.ClientID && p.DateIn.Year == currentYear));
                ViewBag.FilterMessage = "Показано клієнтів, що зверталися у " + currentYear + " році";
            }

            switch (sortOrder)
            {
                // 1.1. Вивести список усіх клієнтів, відсортований за прізвищем
                case "name_asc":
                    clients = clients.OrderBy(s => s.LastName);
                    break;
                default:
                    clients = clients.OrderBy(s => s.ClientID);
                    break;
            }

            return View(clients.ToList());
        }

        // GET: Clients/Details/5
        public ActionResult Details(int? id)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Clients clients = db.Clients.Find(id);
            if (clients == null)
            {
                return HttpNotFound();
            }
            return View(clients);
        }

        // GET: Clients/Create
        public ActionResult Create()
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");
            return View();
        }

        // POST: Clients/Create
        // Чтобы защититься от атак чрезмерной передачи данных, включите определенные свойства, для которых следует установить привязку. Дополнительные 
        // сведения см. в разделе https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "ClientID,FirstName,LastName,MiddleName,PassportNumber,PassportSeries,PassportDate")] Clients clients)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                db.Clients.Add(clients);
                db.SaveChanges();
                RecordLog("Додано клієнта", $"{clients.LastName} {clients.FirstName}");
                return RedirectToAction("Index");
            }

            return View(clients);
        }

        // GET: Clients/Edit/5
        public ActionResult Edit(int? id)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Clients clients = db.Clients.Find(id);
            if (clients == null)
            {
                return HttpNotFound();
            }
            return View(clients);
        }

        // POST: Clients/Edit/5
        // Чтобы защититься от атак чрезмерной передачи данных, включите определенные свойства, для которых следует установить привязку. Дополнительные 
        // сведения см. в разделе https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "ClientID,FirstName,LastName,MiddleName,PassportNumber,PassportSeries,PassportDate")] Clients clients)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                db.Entry(clients).State = EntityState.Modified;
                db.SaveChanges();
                RecordLog("Змінено клієнта", $"{clients.LastName} {clients.FirstName}");
                return RedirectToAction("Index");
            }
            return View(clients);
        }

        // GET: Clients/Delete/5
        public ActionResult Delete(int? id)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Clients clients = db.Clients.Find(id);
            if (clients == null)
            {
                return HttpNotFound();
            }
            return View(clients);
        }

        // POST: Clients/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            Clients clients = db.Clients.Find(id);
            try
            {
                db.Clients.Remove(clients);
                db.SaveChanges();
                RecordLog("Видалено клієнта", $"{clients.LastName} {clients.FirstName}");
                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                ViewBag.ErrorMessage = "Неможливо видалити клієнта, оскільки за ним закріплені активні застави в системі!";
                return View("Delete", clients);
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

        public ActionResult ExportClientsPdf(string searchString, bool? currentYearOnly)
        {
            if (!IsAuthorized()) return RedirectToAction("Login", "Account");

            var clients = db.Clients.AsQueryable();

            if (!String.IsNullOrEmpty(searchString))
                clients = clients.Where(s => s.LastName.Contains(searchString));

            if (currentYearOnly == true)
            {
                int currentYear = DateTime.Now.Year;
                clients = clients.Where(c => db.Pawns.Any(p => p.ClientID == c.ClientID && p.DateIn.Year == currentYear));
            }

            return new ViewAsPdf("ClientsReportPdf", clients.ToList())
            {
                FileName = "Clients_Database.pdf",
                PageOrientation = Rotativa.Options.Orientation.Landscape 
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
