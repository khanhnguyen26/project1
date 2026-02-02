using System;
using System.Data.Entity;
using System.Linq;
using CosmeticsStore.Models;

namespace CosmeticsStore 
{
    public static class DatabaseConfig
    {
        public static void SeedTestData()
        {
            try
            {
                using (var db = new CosmeticsStoreDbContext())
                {
                    // Seed test users for registration validation
                    var existingUsername = "existingUser01";
                    var existingEmail = "exist@example.com";
                    
                    // Clear any existing test data to avoid conflicts
                    var existingTestUsers = db.Customers.Where(x => 
                        x.UserName == existingUsername || 
                        x.Email == existingEmail).ToList();
                    
                    foreach (var user in existingTestUsers)
                    {
                        db.Customers.Remove(user);
                    }
                    db.SaveChanges();

                    // Add fresh test data
                    db.Customers.Add(new Customer
                    {
                        UserName = existingUsername,
                        Password = Commons.GetMD5("Abcd12"), // same as test cases
                        Name = "Existing Test User",
                        Email = existingEmail,
                        Address = "Test Address",
                        Phone = "0909000001",
                        Status = true,
                        Role = "Khách Hàng"
                    });
                    db.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error seeding test data: " + ex.Message);
            }
        }
    }
}