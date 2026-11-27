using LombardDB.Models;
using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Web.Mvc;

namespace LombardDB.Controllers
{
    public class ServiceController : Controller
    {
        private LombardDB2Entities db = new LombardDB2Entities();
        private readonly string BackupFolder = @"D:\Hmwrk\SQL 3course2\LombardDB\Backup\";

        public ActionResult Index()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var files = Directory.Exists(BackupFolder)
                ? Directory.GetFiles(BackupFolder, "*.bak")
                           .Select(f => Path.GetFileName(f))
                           .OrderByDescending(f => f)
                           .ToList()
                : new System.Collections.Generic.List<string>();

            ViewBag.BackupFiles = files;
            return View();
        }

        // ── BACKUP ──────────────────────────────────────────────
        [HttpPost]
        public ActionResult CreateBackup()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            try
            {
                if (!Directory.Exists(BackupFolder))
                    Directory.CreateDirectory(BackupFolder);

                string dbName = db.Database.Connection.Database;
                string fileName = $"Lombard_Backup_{DateTime.Now:yyyyMMdd_HHmm}.bak";
                string fullPath = BackupFolder + fileName;

                string sql = $"BACKUP DATABASE [{dbName}] TO DISK = '{fullPath}' WITH FORMAT, INIT, STATS = 10";
                db.Database.ExecuteSqlCommand(TransactionalBehavior.DoNotEnsureTransaction, sql);

                RecordLog("Резервне копіювання", "Успішно створено: " + fileName);
                TempData["Success"] = $"Резервну копію успішно створено: {fileName}";
            }
            catch (Exception ex)
            {
                RecordLog("Помилка бекапу", ex.Message);
                TempData["Error"] = "Помилка створення backup: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        // ── RESTORE ─────────────────────────────────────────────
        [HttpPost]
        public ActionResult RestoreBackup(string fileName)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(fileName))
            {
                TempData["Error"] = "Файл не вибрано.";
                return RedirectToAction("Index");
            }

            string safeName = Path.GetFileName(fileName);
            string fullPath = Path.Combine(BackupFolder, safeName);

            if (!System.IO.File.Exists(fullPath))
            {
                TempData["Error"] = "Файл не знайдено: " + safeName;
                return RedirectToAction("Index");
            }

            try
            {
                string dbName = db.Database.Connection.Database;

                string masterConnectionString = db.Database.Connection.ConnectionString
                    .Replace(dbName, "master");

                using (var masterConn = new System.Data.SqlClient.SqlConnection(masterConnectionString))
                {
                    masterConn.Open();

                    using (var cmd = new System.Data.SqlClient.SqlCommand(
                        $"ALTER DATABASE [{dbName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE", masterConn))
                    {
                        cmd.ExecuteNonQuery();
                    }

                    using (var cmd = new System.Data.SqlClient.SqlCommand(
                        $"RESTORE DATABASE [{dbName}] FROM DISK = '{fullPath}' WITH REPLACE, RECOVERY", masterConn))
                    {
                        cmd.CommandTimeout = 300; 
                        cmd.ExecuteNonQuery();
                    }

                    using (var cmd = new System.Data.SqlClient.SqlCommand(
                        $"ALTER DATABASE [{dbName}] SET MULTI_USER", masterConn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }

                RecordLog("Відновлення БД", "Відновлено з файлу: " + safeName);
                TempData["Success"] = $"БД успішно відновлено з: {safeName}";
            }
            catch (Exception ex)
            {
                try
                {
                    string dbName = db.Database.Connection.Database;
                    string masterConnectionString = db.Database.Connection.ConnectionString
                        .Replace(dbName, "master");

                    using (var masterConn = new System.Data.SqlClient.SqlConnection(masterConnectionString))
                    {
                        masterConn.Open();
                        using (var cmd = new System.Data.SqlClient.SqlCommand(
                            $"ALTER DATABASE [{dbName}] SET MULTI_USER", masterConn))
                        {
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                catch { }

                RecordLog("Помилка відновлення", ex.Message);
                TempData["Error"] = "Помилка відновлення: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        // ── ARCHIVE ─────────────────────────────────────────────
        [HttpPost]
        public ActionResult ArchiveData()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            try
            {
                DateTime cutoff = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1).AddDays(-1);

                string dbName = db.Database.Connection.Database;
                string fileName = $"Archive_Before_{DateTime.Now:yyyyMMdd_HHmm}.bak";
                string fullPath = BackupFolder + fileName;

                if (!Directory.Exists(BackupFolder))
                    Directory.CreateDirectory(BackupFolder);

                string sqlBackup = $"BACKUP DATABASE [{dbName}] TO DISK = '{fullPath}' WITH FORMAT, INIT";
                db.Database.ExecuteSqlCommand(TransactionalBehavior.DoNotEnsureTransaction, sqlBackup);

                RecordLog("Архівація", $"Створено backup перед архівацією: {fileName}");

                string sqlPayments = $@"
            INSERT INTO PaymentsArchive (PaymentID, PawnID, PaymentDate, Amount, PaymentType)
            SELECT p.PaymentID, p.PawnID, p.PaymentDate, p.Amount, p.PaymentType
            FROM Payments p
            INNER JOIN Pawns pw ON pw.PawnID = p.PawnID
            WHERE pw.DateOut IS NOT NULL 
              AND pw.DateOut <= '{cutoff:yyyy-MM-dd}'
              AND p.PaymentID NOT IN (SELECT PaymentID FROM PaymentsArchive)";

                string sqlSales = $@"
            INSERT INTO SalesArchive (SaleID, PawnID, EmployeeID, SaleDate, SalePrice, BuyerInfo)
            SELECT s.SaleID, s.PawnID, s.EmployeeID, s.SaleDate, s.SalePrice, s.BuyerInfo
            FROM Sales s
            INNER JOIN Pawns pw ON pw.PawnID = s.PawnID
            WHERE pw.DateOut IS NOT NULL 
              AND pw.DateOut <= '{cutoff:yyyy-MM-dd}'
              AND s.SaleID NOT IN (SELECT SaleID FROM SalesArchive)";

                string sqlPawns = $@"
            INSERT INTO PawnsArchive (PawnID, ClientID, CategoryID, EmployeeID, ItemDescription, DateIn, DateOut, LoanAmount, Comission)
            SELECT PawnID, ClientID, CategoryID, EmployeeID, ItemDescription, DateIn, DateOut, LoanAmount, Comission
            FROM Pawns
            WHERE DateOut IS NOT NULL 
              AND DateOut <= '{cutoff:yyyy-MM-dd}'
              AND PawnID NOT IN (SELECT PawnID FROM PawnsArchive)";

                string sqlDelPayments = $@"
            DELETE FROM Payments WHERE PawnID IN (
                SELECT PawnID FROM Pawns 
                WHERE DateOut IS NOT NULL AND DateOut <= '{cutoff:yyyy-MM-dd}')";

                string sqlDelSales = $@"
            DELETE FROM Sales WHERE PawnID IN (
                SELECT PawnID FROM Pawns 
                WHERE DateOut IS NOT NULL AND DateOut <= '{cutoff:yyyy-MM-dd}')";

                string sqlDelPawns = $@"
            DELETE FROM Pawns 
            WHERE DateOut IS NOT NULL AND DateOut <= '{cutoff:yyyy-MM-dd}'";

                db.Database.ExecuteSqlCommand(TransactionalBehavior.DoNotEnsureTransaction, sqlPayments);
                db.Database.ExecuteSqlCommand(TransactionalBehavior.DoNotEnsureTransaction, sqlSales);
                db.Database.ExecuteSqlCommand(TransactionalBehavior.DoNotEnsureTransaction, sqlPawns);
                db.Database.ExecuteSqlCommand(TransactionalBehavior.DoNotEnsureTransaction, sqlDelPayments);
                db.Database.ExecuteSqlCommand(TransactionalBehavior.DoNotEnsureTransaction, sqlDelSales);
                db.Database.ExecuteSqlCommand(TransactionalBehavior.DoNotEnsureTransaction, sqlDelPawns);

                RecordLog("Архівація", $"Заархівовано закриті застави до {cutoff:dd.MM.yyyy}. Backup: {fileName}");
                TempData["Success"] = $"Архівацію виконано до {cutoff:dd.MM.yyyy}. Backup збережено: {fileName}";
            }
            catch (Exception ex)
            {
                RecordLog("Помилка архівації", ex.Message);
                TempData["Error"] = "Помилка архівації: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        // ── LOGS ────────────────────────────────────────────────
        public ActionResult ViewLogs(string userFilter)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var logs = db.UserLogs.AsQueryable();
            if (!string.IsNullOrEmpty(userFilter))
                logs = logs.Where(l => l.UserLogin.Contains(userFilter));

            return View(logs.OrderByDescending(l => l.Timestamp).Take(100).ToList());
        }

        // ── HELPERS ─────────────────────────────────────────────
        private bool IsAdmin() =>
            Session["UserRole"] != null && (UserRole)Session["UserRole"] == UserRole.Admin;

        private void RecordLog(string action, string details = "")
        {
            try
            {
                db.UserLogs.Add(new UserLogs
                {
                    UserLogin = Session["UserLogin"]?.ToString() ?? "Unknown",
                    Action = action,
                    Timestamp = DateTime.Now,
                    Details = details
                });
                db.SaveChanges();
            }
            catch { }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}