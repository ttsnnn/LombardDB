using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using LombardDB;

namespace LombardDB.Controllers
{
    public class UserLogsController : Controller
    {
        private LombardDB2Entities db = new LombardDB2Entities();

        // GET: UserLogs
        public ActionResult Index(string userFilter, string actionFilter,
    DateTime? dateFrom, DateTime? dateTo)
        {
            var logs = db.UserLogs.AsQueryable();

            if (!string.IsNullOrEmpty(userFilter))
                logs = logs.Where(l => l.UserLogin.Contains(userFilter));

            if (!string.IsNullOrEmpty(actionFilter))
                logs = logs.Where(l => l.Action.Contains(actionFilter));

            if (dateFrom.HasValue)
                logs = logs.Where(l => l.Timestamp != null &&
                    l.Timestamp >= dateFrom.Value);

            if (dateTo.HasValue)
            {
                DateTime dateToEnd = dateTo.Value.AddDays(1);
                logs = logs.Where(l => l.Timestamp != null &&
                    l.Timestamp <= dateToEnd);
            }

            ViewBag.UserFilter = userFilter;
            ViewBag.ActionFilter = actionFilter;
            ViewBag.DateFrom = dateFrom?.ToString("yyyy-MM-dd");
            ViewBag.DateTo = dateTo?.ToString("yyyy-MM-dd");

            return View(logs.OrderByDescending(l => l.Timestamp).ToList());
        }

        // GET: UserLogs/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            UserLogs userLogs = db.UserLogs.Find(id);
            if (userLogs == null)
            {
                return HttpNotFound();
            }
            return View(userLogs);
        }

        // GET: UserLogs/Create
        public ActionResult Create()
        {
            return View();
        }

        // POST: UserLogs/Create
        // Чтобы защититься от атак чрезмерной передачи данных, включите определенные свойства, для которых следует установить привязку. Дополнительные 
        // сведения см. в разделе https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Action,Details")] UserLogs userLogs)
        {
            if (ModelState.IsValid)
            {
                userLogs.UserLogin = User.Identity.Name;
                userLogs.Timestamp = DateTime.Now;      
                db.UserLogs.Add(userLogs);
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            return View(userLogs);
        }

        // GET: UserLogs/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            UserLogs userLogs = db.UserLogs.Find(id);
            if (userLogs == null)
            {
                return HttpNotFound();
            }
            return View(userLogs);
        }

        // POST: UserLogs/Edit/5
        // Чтобы защититься от атак чрезмерной передачи данных, включите определенные свойства, для которых следует установить привязку. Дополнительные 
        // сведения см. в разделе https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Id,UserLogin,Action,Timestamp,Details")] UserLogs userLogs)
        {
            if (ModelState.IsValid)
            {
                db.Entry(userLogs).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            return View(userLogs);
        }

        // GET: UserLogs/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            UserLogs userLogs = db.UserLogs.Find(id);
            if (userLogs == null)
            {
                return HttpNotFound();
            }
            return View(userLogs);
        }

        // POST: UserLogs/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            UserLogs userLogs = db.UserLogs.Find(id);
            db.UserLogs.Remove(userLogs);
            db.SaveChanges();
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
