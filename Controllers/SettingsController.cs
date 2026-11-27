using System;
using System.Linq;
using System.Web.Mvc;
using LombardDB.Models;

namespace LombardDB.Controllers
{
    public class SettingsController : Controller
    {
        private LombardDB2Entities db = new LombardDB2Entities();

        public ActionResult Index()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var startVal = GetSetting("PeriodStart");
            var endVal = GetSetting("PeriodEnd");

            ViewBag.StartDate = startVal ?? DateTime.Now.ToString("yyyy-01-01");
            ViewBag.EndDate = endVal ?? DateTime.Now.ToString("yyyy-12-31");

            if (DateTime.TryParse(startVal, out DateTime s)) Session["PeriodStart"] = s;
            if (DateTime.TryParse(endVal, out DateTime e)) Session["PeriodEnd"] = e;

            return View();
        }

        [HttpPost]
        public ActionResult SavePeriod(DateTime start, DateTime end)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (start >= end)
            {
                TempData["Error"] = "Дата початку має бути раніше дати закінчення.";
                return RedirectToAction("Index");
            }

            string user = Session["UserLogin"]?.ToString() ?? "Unknown";

            SaveSetting("PeriodStart", start.ToString("yyyy-MM-dd"), user);
            SaveSetting("PeriodEnd", end.ToString("yyyy-MM-dd"), user);

            Session["PeriodStart"] = start;
            Session["PeriodEnd"] = end;

            db.UserLogs.Add(new UserLogs
            {
                UserLogin = user,
                Action = "Зміна облікового періоду",
                Timestamp = DateTime.Now,
                Details = $"{start:dd.MM.yyyy} – {end:dd.MM.yyyy}"
            });
            db.SaveChanges();

            TempData["Success"] = $"Обліковий період встановлено: {start:dd.MM.yyyy} – {end:dd.MM.yyyy}";
            return RedirectToAction("Index");
        }

        // ── Helpers ───────────────────────────────────────────
        private string GetSetting(string key)
        {
            return db.SystemSettings
                     .Where(s => s.SettingKey == key)
                     .Select(s => s.SettingValue)
                     .FirstOrDefault();
        }

        private void SaveSetting(string key, string value, string user)
        {
            var setting = db.SystemSettings.FirstOrDefault(s => s.SettingKey == key);
            if (setting == null)
            {
                db.SystemSettings.Add(new SystemSettings
                {
                    SettingKey = key,
                    SettingValue = value,
                    UpdatedBy = user,
                    UpdatedAt = DateTime.Now
                });
            }
            else
            {
                setting.SettingValue = value;
                setting.UpdatedBy = user;
                setting.UpdatedAt = DateTime.Now;
            }
            db.SaveChanges();
        }

        private bool IsAdmin() =>
            Session["UserRole"] != null && (UserRole)Session["UserRole"] == UserRole.Admin;

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}