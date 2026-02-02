using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using CosmeticsStore.Models;
using System.Data.Entity.Validation;

namespace CosmeticsStore.Controllers
{
    public class AuthenSitesController : Controller
    {
        CosmeticsStoreDbContext db = new CosmeticsStoreDbContext();

        // GET: Authen
        public ActionResult Login()
        {
            return View();
        }
        public ActionResult Dotask()
        {
            // Lightweight server-side diagnostic log for UI test troubleshooting.
            try
            {
                var logPath = Server.MapPath("~/App_Data/login_log.txt");
                var now = DateTime.UtcNow.ToString("o");
                var incoming = Request?.HttpMethod + " " + Request?.Url?.AbsolutePath;
                System.IO.File.AppendAllText(logPath, $"{now} | Enter Dotask | {incoming}\r\n");
            }
            catch { }
            // Read raw values without triggering ASP.NET request validation exceptions
            string rawAccount = string.Empty;
            string rawPassword = string.Empty;
            try
            {
                // Request.Unvalidated is available on HttpRequestBase and returns values without request validation
                rawAccount = Request.Unvalidated?["account"] ?? string.Empty;
                rawPassword = Request.Unvalidated?["password"] ?? string.Empty;
            }
            catch
            {
                // Fallback if Unvalidated is not available for some reason
                rawAccount = Request["account"] ?? string.Empty;
                rawPassword = Request["password"] ?? string.Empty;
            }

            // Defensive checks: ensure required fields are present
            if (string.IsNullOrWhiteSpace(rawAccount) || string.IsNullOrWhiteSpace(rawPassword))
            {
                ModelState.AddModelError("ErrorLogin", "Tài khoản hoặc mật khẩu không được để trống!");
                return View("Login");
            }

            // Basic sanitation: reject obviously malicious input patterns (simple XSS/SQLi heuristics)
            // These guards are conservative; adjust patterns as needed.
            var accLower = rawAccount.ToLowerInvariant();
            if (rawAccount.Length > 100 || accLower.Contains("<script") || rawAccount.Contains("<") || rawAccount.Contains(">") || rawAccount.Contains("--") || rawAccount.Contains(";") )
            {
                ModelState.AddModelError("ErrorLogin", "Dữ liệu nhập không hợp lệ!");
                return View("Login");
            }

            string account = rawAccount.Trim();
            string password = rawPassword;

            var f_password = Commons.GetMD5(password);
            var data = db.Customers.Where(s => s.UserName.Equals(account) && s.Password.Equals(f_password) && s.Status != false).ToList();

            if (data.Count() > 0)
            {
                // set session and ensure cookie flags are secure where possible
                Session["user"] = data.FirstOrDefault();
                try
                {
                    // Ensure the session cookie has secure flags set for the browser tests.
                    // In some hosting scenarios the session cookie may be managed by the session module
                    // and not yet present on Response.Cookies; create/replace it explicitly so Selenium
                    // can observe HttpOnly and Secure flags.
                    try
                    {
                        var sessionId = Session?.SessionID ?? string.Empty;
                        var sessCookie = new System.Web.HttpCookie("ASP.NET_SessionId", sessionId)
                        {
                            HttpOnly = true,
                            Secure = Request.IsSecureConnection
                        };
                        // Remove any existing cookie and add ours with the desired flags
                        System.Web.HttpContext.Current.Response.Cookies.Remove("ASP.NET_SessionId");
                        System.Web.HttpContext.Current.Response.Cookies.Add(sessCookie);
                    }
                    catch { }
                }
                catch { }
                // prevent browser caching of authenticated pages so Logout+Back does not show protected UI
                Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);
                Response.Cache.SetNoStore();
                Response.Cache.SetExpires(DateTime.UtcNow.AddDays(-1));
                if (Session["GioHang"] == null)
                {
                    return RedirectToAction("Index", "Home");
                }
                return RedirectToAction("XemGioHang", "Cart");
            }
            else
            {
                ModelState.AddModelError("ErrorLogin", "Tài khoản hoặc mật khẩu không chính sác!");
                return View("Login");

            }

        }
        public ActionResult Logout()
        {
            Session["user"] = null;
            try
            {
                // Expire the session cookie so browser/back navigation doesn't show protected UI.
                var expired = new System.Web.HttpCookie("ASP.NET_SessionId", string.Empty)
                {
                    Expires = DateTime.UtcNow.AddDays(-1),
                    HttpOnly = true,
                    Secure = Request.IsSecureConnection
                };
                Response.Cookies.Remove("ASP.NET_SessionId");
                Response.Cookies.Add(expired);
            }
            catch { }
            return RedirectToAction("Index", "Home");
        }
        // GET: Admin/Customers/Create
        public ActionResult Register()
        {
            return View();
        }

      
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register([Bind(Include = "UserName,Password,PasswordConfirm,Name,Address,Email,Phone,Role")] Customer customer)
        {
            // Write early entry diagnostic to see if we reach this point and what raw form data looks like
            try
            {
                var logPath = Server.MapPath("~/App_Data/register_debug_early.txt");
                var form = Request?.Form;
                if (form != null)
                {
                    var header = DateTime.UtcNow.ToString("o") + " | Early Register entry point\r\n";
                    var sb = new System.Text.StringBuilder(header);
                    foreach (var key in form.AllKeys)
                    {
                        sb.AppendLine($"{key}={form[key]}");
                    }
                    System.IO.File.AppendAllText(logPath, sb.ToString() + "\r\n");
                }
            }
            catch { }

            // Basic validation
            if (customer == null)
            {
                ModelState.AddModelError("", "Dữ liệu không hợp lệ");
                return View();
            }            // Early validation of passwords - do this BEFORE any other validation
            var rawPassword = (customer?.Password ?? string.Empty).Trim();
            var rawPasswordConfirm = (customer?.PasswordConfirm ?? string.Empty).Trim();
            
            // Always log what we received for debugging
            try
            {
                var logPath = Server.MapPath("~/App_Data/register_debug_early.txt");
                var header = DateTime.UtcNow.ToString("o") + " | Early password check\r\n";
                var sb = new System.Text.StringBuilder(header);
                sb.AppendLine($"RawPassword={rawPassword}");
                sb.AppendLine($"RawPasswordConfirm={rawPasswordConfirm}");
                if (rawPassword != rawPasswordConfirm)
                {
                    sb.AppendLine("MISMATCH detected in raw values");
                    sb.AppendLine($"Password length: {rawPassword.Length}");
                    sb.AppendLine($"PasswordConfirm length: {rawPasswordConfirm.Length}");
                    // Log character codes
                    if (!string.IsNullOrEmpty(rawPassword))
                    {
                        var codes = rawPassword.Select(c => ((int)c).ToString());
                        sb.AppendLine("PasswordCodes=" + string.Join(",", codes));
                    }
                    if (!string.IsNullOrEmpty(rawPasswordConfirm))
                    {
                        var codes = rawPasswordConfirm.Select(c => ((int)c).ToString());
                        sb.AppendLine("PasswordConfirmCodes=" + string.Join(",", codes));
                    }
                }
                System.IO.File.AppendAllText(logPath, sb.ToString() + "\r\n");
            }
            catch { }

            // Required field validation
            if (string.IsNullOrWhiteSpace(customer.UserName))
                ModelState.AddModelError("UserName", "Tài khoản không được để trống");
            if (string.IsNullOrWhiteSpace(rawPassword))
                ModelState.AddModelError("Password", "Mật khẩu không được để trống");
            if (string.IsNullOrWhiteSpace(rawPasswordConfirm))
                ModelState.AddModelError("PasswordConfirm", "Mật khẩu xác nhận không được để trống");
            else if (rawPassword != rawPasswordConfirm)  // Direct string comparison after trim
                ModelState.AddModelError("PasswordConfirm", "Mật khẩu xác nhận không khớp");
            if (string.IsNullOrWhiteSpace(customer.Name))
                ModelState.AddModelError("Name", "Họ tên không được để trống");
            if (string.IsNullOrWhiteSpace(customer.Email))
                ModelState.AddModelError("Email", "Email không được để trống");
            if (string.IsNullOrWhiteSpace(customer.Phone))
                ModelState.AddModelError("Phone", "Số điện thoại không được để trống");
            if (string.IsNullOrWhiteSpace(customer.Address))
                ModelState.AddModelError("Address", "Địa chỉ không được để trống");

            // Validate password confirmation
            // Normalize & sanitize both sides before comparing to avoid invisible/unexpected chars
            Func<string, string> normalizeForCompare = s =>
            {
                if (s == null) return string.Empty;
                try
                {
                    // Normalize Unicode form to Form C (composed), trim whitespace, and remove common
                    // zero-width / BOM characters that may be accidentally inserted by some input methods.
                    var normalized = s.Normalize(System.Text.NormalizationForm.FormC).Trim();
                    normalized = System.Text.RegularExpressions.Regex.Replace(normalized, "[\u200B\u200C\u200D\uFEFF]", "");
                    return normalized;
                }
                catch
                {
                    return s?.Trim() ?? string.Empty;
                }
            };

            var normPwd = normalizeForCompare(customer.Password);
            var normPwdConfirm = normalizeForCompare(customer.PasswordConfirm);

            // Write normalized values to the early debug log as well (safe for local debugging)
            try
            {
                var early = Server.MapPath("~/App_Data/register_debug_early.txt");
                var sbEarly = new System.Text.StringBuilder();
                sbEarly.AppendLine(DateTime.UtcNow.ToString("o") + " | NormalizedPasswords | User:" + (customer?.UserName ?? ""));
                sbEarly.AppendLine("NormPassword=" + normPwd);
                sbEarly.AppendLine("NormPasswordConfirm=" + normPwdConfirm);
                System.IO.File.AppendAllText(early, sbEarly.ToString() + "\r\n");
            }
            catch { }

            if (!string.Equals(normPwd, normPwdConfirm, StringComparison.Ordinal))
            {
                // Diagnostic: write per-character code points to a small debug file so we can detect
                // invisible characters (zero-width, BOM, trailing whitespace, etc.) that are not
                // visible in the raw Request.Form dump.
                try
                {
                    var diagPath = Server.MapPath("~/App_Data/register_debug_chars.txt");
                    var sbDiag = new System.Text.StringBuilder();
                    sbDiag.AppendLine(DateTime.UtcNow.ToString("o") + " | Password mismatch diag for user: " + (customer?.UserName ?? ""));

                    if (customer?.Password != null)
                    {
                        var codes = customer.Password.Select(c => ((int)c).ToString());
                        sbDiag.AppendLine("PasswordCodes=" + string.Join(",", codes));
                    }
                    else
                    {
                        sbDiag.AppendLine("PasswordCodes=");
                    }

                    if (customer?.PasswordConfirm != null)
                    {
                        var codes2 = customer.PasswordConfirm.Select(c => ((int)c).ToString());
                        sbDiag.AppendLine("PasswordConfirmCodes=" + string.Join(",", codes2));
                    }
                    else
                    {
                        sbDiag.AppendLine("PasswordConfirmCodes=");
                    }

                    // Also log the normalized code points for comparison
                    if (!string.IsNullOrEmpty(normPwd))
                    {
                        var normCodes = normPwd.Select(c => ((int)c).ToString());
                        sbDiag.AppendLine("NormPasswordCodes=" + string.Join(",", normCodes));
                    }
                    if (!string.IsNullOrEmpty(normPwdConfirm))
                    {
                        var normCodes2 = normPwdConfirm.Select(c => ((int)c).ToString());
                        sbDiag.AppendLine("NormPasswordConfirmCodes=" + string.Join(",", normCodes2));
                    }

                    System.IO.File.AppendAllText(diagPath, sbDiag.ToString() + "\r\n");
                }
                catch { }

                ModelState.AddModelError("PasswordConfirm", "Mật khẩu xác nhận không khớp");
            }
            else
            {
                // If they match after normalization, use normalized value for storing/hash step below
                rawPassword = normPwd ?? string.Empty;
            }

            try 
            {
                // Check for duplicates
                if (db.Customers.Any(x => x.UserName == customer.UserName))
                {
                    // Add both a field-level error and a model-level error so the ValidationMessage
                    // and the ValidationSummary (.form-info) both contain the message for UITests.
                    ModelState.AddModelError("UserName", "Tài khoản đã tồn tại!");
                    ModelState.AddModelError("", "Tài khoản đã tồn tại!");
                }
                if (db.Customers.Any(x => x.Email == customer.Email))
                {
                    ModelState.AddModelError("Email", "Email đã tồn tại!");
                    ModelState.AddModelError("", "Email đã tồn tại!");
                }

                if (ModelState.IsValid)
                {
                    // Set default values
                    customer.Status = true;
                    customer.Role = "Khách Hàng";
                    customer.Password = Commons.GetMD5(rawPassword);
                    customer.Image = null;
                    customer.Question = null;
                    customer.Answer = null;

                    // Add and save
                    db.Customers.Add(customer);
                    db.SaveChanges();

                    // Log success
                    try
                    {
                        var logPath = Server.MapPath("~/App_Data/register_success_log.txt");
                        System.IO.File.AppendAllText(logPath, DateTime.UtcNow.ToString("o") + " | Register success: " + customer.UserName + "\r\n");
                    }
                    catch { }

                    return RedirectToAction("Login");
                }
            }
            catch (DbEntityValidationException ex)
            {
                foreach (var entry in ex.EntityValidationErrors)
                {
                    foreach (var ve in entry.ValidationErrors)
                    {
                        var key = ve.PropertyName ?? string.Empty;
                        var msg = ve.ErrorMessage ?? "Lỗi xác thực dữ liệu";
                        ModelState.AddModelError(key == string.Empty ? "" : key, msg);
                    }
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Có lỗi xảy ra khi đăng ký. Vui lòng thử lại.");
                try
                {
                    var logPath = Server.MapPath("~/App_Data/register_error_log.txt");
                    System.IO.File.AppendAllText(logPath, DateTime.UtcNow.ToString("o") + " | Register error: " + ex.Message + "\r\n");
                }
                catch { }
            }

                // If we got this far, something failed — write a masked diagnostic log and redisplay form
                try
                {
                    var logPath = Server.MapPath("~/App_Data/register_debug_log.txt");
                    Func<string, string> mask = s =>
                    {
                        if (string.IsNullOrEmpty(s)) return "";
                        if (s.Length <= 2) return new string('*', s.Length);
                        return s.Substring(0, 1) + new string('*', Math.Max(0, s.Length - 2)) + s.Substring(s.Length - 1);
                    };

                    var header = DateTime.UtcNow.ToString("o") + " | Register failed | User:" + (customer?.UserName ?? "")
                        + " | PasswordLen:" + rawPassword.Length + " | PasswordConfirmLen:" + rawPasswordConfirm.Length
                        + " | PasswordMasked:" + mask(rawPassword) + " | PasswordConfirmMasked:" + mask(rawPasswordConfirm) + "\r\n";

                    System.Text.StringBuilder sb = new System.Text.StringBuilder();
                    foreach (var kv in ModelState)
                    {
                        foreach (var e in kv.Value.Errors)
                        {
                            sb.AppendLine($"{kv.Key}: {e.ErrorMessage}");
                        }
                    }

                    // Also dump the raw Request.Form keys/values for debugging (CAUTION: contains passwords).
                    try
                    {
                        var form = Request?.Form;
                        if (form != null && form.AllKeys.Length > 0)
                        {
                            sb.AppendLine("--- Raw Request.Form ---");
                            foreach (var k in form.AllKeys)
                            {
                                sb.AppendLine($"{k}={form[k]}");
                            }
                        }
                    }
                    catch { }

                    System.IO.File.AppendAllText(logPath, header + sb.ToString() + "\r\n");
                }
                catch { }

            // If we got this far, something failed, redisplay form
            return View(customer);
        }
        public ActionResult EditAccount(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Customer customer = db.Customers.Find(id);
            if (customer == null)
            {
                return HttpNotFound();
            }
            return View(customer);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditAccount([Bind(Include = "CustomerID,UserName,Password,Name,Image,Address,Email,Phone,AgentID,Status,Question,Answer")] Customer customer)
        {
            if (ModelState.IsValid)
            {
                var MaHMD5 = Commons.GetMD5(customer.Password);
                customer.Password = MaHMD5;
                db.Entry(customer).State = EntityState.Modified;
                db.SaveChanges();
                Session["user"] = null;
                return RedirectToAction("Index","Home");
            }
            return View(customer);
        }
    }
}