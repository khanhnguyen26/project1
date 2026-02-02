using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Principal;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using System.Web.Security;
using CosmeticsStore;
using CosmeticsStore.Models;

namespace CosmeticsStore
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
            
            // Seed test data for UI tests
            DatabaseConfig.SeedTestData();
            //Kiểm tra nếu chưa tồn tại file thì tạo file Count_Visited.txt
            Application["SoNguoiTruyCap"] = 0;
            Application["SoNguoiDangOnline"] = 0;
        }
        protected void Application_Error(object sender, EventArgs e)
        {
            try
            {
                var ex = Server.GetLastError();
                // Log basic error info for UI test troubleshooting
                try
                {
                    var path = Server.MapPath("~/App_Data/global_error_log.txt");
                    System.IO.File.AppendAllText(path, DateTime.UtcNow.ToString("o") + " | Application_Error: " + (ex?.GetType().FullName ?? "") + " - " + (ex?.Message ?? "") + "\r\n");
                }
                catch { }

                // If antiforgery validation failed, redirect to a friendly error page so UI tests can detect it.
                if (ex != null)
                {
                    var text = ex.ToString() ?? string.Empty;
                    if (ex.GetType().Name.IndexOf("HttpAntiForgeryException", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        text.IndexOf("AntiForgery", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        text.IndexOf("ValidateAntiForgeryToken", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        // Clear error and redirect to /Error
                        try { Server.ClearError(); } catch { }
                        try { Response.Clear(); } catch { }
                        try { Response.Redirect("/Error", true); } catch { }
                        return;
                    }
                }
            }
            catch { }
        }
        protected void Session_Start()
        {
            Application.Lock(); // Dùng để đồng bộ hóa 
            Application["SoNguoiTruyCap"] = (int)Application["SoNguoiTruyCap"] + 1;
            Application["SoNguoiDangOnline"] = (int)Application["SoNguoiDangOnline"] + 1;
            //Application["Online"] = (int)Application["Online"] + 1;
            Application.UnLock();
        }
        protected void Session_End()
        {
            Application.Lock(); // Dùng để đồng bộ hóa 
            Application["SoNguoiDangOnline"] = (int)Application["SoNguoiDangOnline"] - 1;
            Application.UnLock();

        }
        public void Application_End()
        {
            Application.Lock();
            Application["SoNguoiDangOnline"] = (int)Application["SoNguoiDangOnline"] - 1;
            Application.UnLock();
        }
        protected void Application_AuthenticateRequest(Object sender, EventArgs e)
        {
            var TaiKhoanCookie = Context.Request.Cookies[FormsAuthentication.FormsCookieName];
            if (TaiKhoanCookie != null)
            {
                var authTicket = FormsAuthentication.Decrypt(TaiKhoanCookie.Value);
                var Quyen = authTicket.UserData.Split(new Char[] { ',' });
                var userPrincipal = new GenericPrincipal(new GenericIdentity(authTicket.Name), Quyen);
                Context.User = userPrincipal;
            }
        }

    }
}
