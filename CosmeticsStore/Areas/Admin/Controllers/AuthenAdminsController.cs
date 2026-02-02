using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using CosmeticsStore.Models;

namespace CosmeticsStore.Areas.Admin.Controllers
{
    public class AuthenAdminsController : Controller
    {
        CosmeticsStoreDbContext db = new CosmeticsStoreDbContext();
        // GET: Admin/Login
        public ActionResult Login()
        {
            return View();
       
        }
        public ActionResult Dotask()
        {
            string rawAccount = string.Empty;
            string rawPassword = string.Empty;
            try
            {
                rawAccount = Request.Unvalidated?["account"] ?? string.Empty;
                rawPassword = Request.Unvalidated?["password"] ?? string.Empty;
            }
            catch
            {
                rawAccount = Request["account"] ?? string.Empty;
                rawPassword = Request["password"] ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(rawAccount) || string.IsNullOrWhiteSpace(rawPassword))
            {
                ModelState.AddModelError("ErrorAdmin", "Tài khoản hoặc mật khẩu không được để trống!");
                return View("Login");
            }

            var accLower = rawAccount.ToLowerInvariant();
            if (rawAccount.Length > 100 || accLower.Contains("<script") || rawAccount.Contains("<") || rawAccount.Contains(">") || rawAccount.Contains("--") || rawAccount.Contains(";") )
            {
                ModelState.AddModelError("ErrorAdmin", "Dữ liệu nhập không hợp lệ!");
                return View("Login");
            }

            string account = rawAccount.Trim();
            string password = rawPassword;
            var f_password = Commons.GetMD5(password);
            var data = db.Customers.Where(s => s.UserName.Equals(account) && s.Password.Equals(f_password) && s.Status != false && s.Role == "Chủ cửa hàng"|| s.Role == "Nhân viên");
            if (data.Count() > 0)
            {
                Session["admin"] = data.FirstOrDefault();
                return RedirectToAction("Index", "Dashboard");
            }
            else
            {
               ModelState.AddModelError("ErrorAdmin", "Tài khoản hoặc mật khẩu không chính sác!");
                return View("Login");
            }

        }
        public ActionResult Logout()
        {
            Session["admin"] = null;
            return RedirectToAction("Login", "AuthenAdmins");
        }
    }
}