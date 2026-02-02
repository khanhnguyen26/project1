using System;
using System.Linq;

namespace CosmeticsStore.Models
{
    public class CartItems
    {
        public int MaSP { get; set; }
        public string TenSP { get; set; } = string.Empty;
        public int SoLuong { get; set; }
        public decimal DonGia { get; set; }
        public decimal ThanhTien { get; set; }
        public string HinhAnh { get; set; } = string.Empty;

        // Validation cho số lượng
        public bool IsValidQuantity()
        {
            return SoLuong > 0;
        }

        // Cập nhật thành tiền
        public void UpdateThanhTien()
        {
            if (SoLuong < 1) SoLuong = 1;
            ThanhTien = DonGia * SoLuong;
        }

        public CartItems(int iMaSP)
        {
            using (CosmeticsStoreDbContext db = new CosmeticsStoreDbContext())
            {
                this.MaSP = iMaSP;
                Product sp = db.Products.Single(n => n.ProductID == iMaSP);
                this.TenSP = sp.Name ?? string.Empty;
                this.HinhAnh = sp.Image1 ?? string.Empty;
                this.DonGia = sp.Price ?? 0;
                this.SoLuong = 1;
                this.ThanhTien = DonGia * this.SoLuong;
            }
        }

        public CartItems(int iMaSP, int sl)
        {
            using (CosmeticsStoreDbContext db = new CosmeticsStoreDbContext())
            {
                this.MaSP = iMaSP;
                Product sp = db.Products.Single(n => n.ProductID == iMaSP);
                this.TenSP = sp.Name ?? string.Empty;
                this.HinhAnh = sp.Image1 ?? string.Empty;
                this.DonGia = sp.Price ?? 0;
                this.SoLuong = (sl <= 0) ? 1 : sl;
                this.ThanhTien = DonGia * this.SoLuong;
            }
        }

        public CartItems()
        {
            TenSP = string.Empty;
            HinhAnh = string.Empty;
            SoLuong = 1;
            DonGia = 0;
            ThanhTien = 0;
        }
    }
}