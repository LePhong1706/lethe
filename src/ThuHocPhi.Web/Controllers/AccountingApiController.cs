using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThuHocPhi.Infrastructure.Data;

namespace ThuHocPhi.Web.Controllers;

[ApiController]
[Route("api/ke-toan")]
[Authorize(Roles = "PhongTaiChinh,Administrator")]
public sealed class AccountingApiController : ControllerBase
{
    private readonly ThuHocPhiDbContext _dbContext;

    public AccountingApiController(ThuHocPhiDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("cong-no")]
    public async Task<IActionResult> GetCongNoAsync([FromQuery] string maHocKy, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(maHocKy))
        {
            return BadRequest("MaHocKy is required.");
        }

        var creditTotals = await _dbContext.CongNoChiTiet
            .AsNoTracking()
            .Where(x => x.LoaiDong == "HP_TINCHI")
            .GroupBy(x => x.MaCongNo)
            .Select(g => new { g.Key, SoTinChi = g.Sum(x => x.SoLuong) })
            .ToDictionaryAsync(x => x.Key, x => x.SoTinChi, cancellationToken);

        var list = await (from cn in _dbContext.CongNo.AsNoTracking()
                          join sv in _dbContext.SinhVien.AsNoTracking() on cn.MaSV equals sv.MaSV
                          where cn.MaHocKy == maHocKy
                          orderby sv.HoTen
                          select new
                          {
                              maSv = cn.MaSV,
                              hoTen = sv.HoTen,
                              ngaySinh = sv.NgaySinh,
                              lop = sv.MaLopCN,
                              khoaDaoTao = sv.MaKhoaHoc,
                              tongPhaiNop = cn.TongPhaiNop,
                              tienMienGiam = cn.TienMienGiam,
                              tongDaNop = cn.TongDaNop,
                              conNo = cn.ConNo,
                              maCongNo = cn.MaCongNo
                          })
            .ToListAsync(cancellationToken);

        var result = new List<object>();
        foreach (var item in list)
        {
            creditTotals.TryGetValue(item.maCongNo, out var soTinChi);
            result.Add(new
            {
                item.maSv,
                item.hoTen,
                item.ngaySinh,
                item.lop,
                item.khoaDaoTao,
                soTinChi = (int)soTinChi,
                item.tongPhaiNop,
                item.tienMienGiam,
                hocPhiSauMienGiam = item.tongPhaiNop - item.tienMienGiam,
                item.tongDaNop,
                item.conNo
            });
        }

        return Ok(result);
    }

    [HttpGet("giao-dich")]
    public async Task<IActionResult> GetGiaoDichAsync([FromQuery] string maSv, [FromQuery] string? maHocKy, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(maSv))
        {
            return BadRequest("MaSV is required.");
        }

        var query = from gd in _dbContext.GiaoDich.AsNoTracking()
                    join cn in _dbContext.CongNo.AsNoTracking() on gd.MaCongNo equals cn.MaCongNo
                    join bl in _dbContext.BienLai.AsNoTracking() on gd.MaGiaoDich equals bl.MaGiaoDich into bls
                    from bl in bls.DefaultIfEmpty()
                    where cn.MaSV == maSv
                    select new
                    {
                        gd.MaGiaoDich,
                        gd.SoTien,
                        gd.MaPhuongThuc,
                        gd.MaGiaoDichNganHang,
                        gd.NgayGiaoDich,
                        cn.MaHocKy,
                        SoBienLai = bl != null ? bl.SoBienLai : null
                    };

        if (!string.IsNullOrWhiteSpace(maHocKy))
        {
            query = query.Where(x => x.MaHocKy == maHocKy);
        }

        var data = await query
            .OrderByDescending(x => x.NgayGiaoDich)
            .ToListAsync(cancellationToken);

        return Ok(data);
    }
[HttpGet("dashboard")]
public async Task<IActionResult> GetDashboardAsync(
    [FromQuery] string maHocKy,
    CancellationToken cancellationToken)
{
    if (string.IsNullOrWhiteSpace(maHocKy))
        return BadRequest("MaHocKy is required.");

    // Tổng hợp công nợ
    var tongHop = await _dbContext.CongNo
        .AsNoTracking()
        .Where(x => x.MaHocKy == maHocKy)
        .GroupBy(x => 1)
        .Select(g => new
        {
            TongSinhVien = g.Count(),
            TongPhaiThu = g.Sum(x => x.TongPhaiNop),
            TongMienGiam = g.Sum(x => x.TienMienGiam),
            TongDaThu = g.Sum(x => x.TongDaNop),
            TongConNo = g.Sum(x => x.ConNo)
        })
        .FirstOrDefaultAsync(cancellationToken);

    // Số tín chỉ theo sinh viên
    var tinChiMap = await _dbContext.CongNoChiTiet
        .AsNoTracking()
        .Where(x => x.LoaiDong == "HP_TINCHI")
        .GroupBy(x => x.MaCongNo)
        .Select(g => new { g.Key, SoTinChi = g.Sum(x => x.SoLuong) })
        .ToDictionaryAsync(x => x.Key, x => (int)x.SoTinChi, cancellationToken);

    // Danh sách chi tiết
    var danhSach = await (
        from cn in _dbContext.CongNo.AsNoTracking()
        join sv in _dbContext.SinhVien.AsNoTracking() on cn.MaSV equals sv.MaSV
        where cn.MaHocKy == maHocKy
        orderby sv.HoTen
        select new
        {
            cn.MaCongNo,
            sv.HoTen,
            sv.NgaySinh,
            sv.MaLopCN,
            cn.TongPhaiNop,
            cn.TienMienGiam
        }
    ).ToListAsync(cancellationToken);

    var result = danhSach.Select((x, index) => new
    {
        STT = index + 1,
        x.HoTen,
        NgaySinh = x.NgaySinh?.ToString("dd/MM/yyyy"),
        LopChuyenNganh = x.MaLopCN,
        SoTinChiDangKy = tinChiMap.TryGetValue(x.MaCongNo, out var tc) ? tc : 0,
        ThanhTien = x.TongPhaiNop,
        HocPhiSauMienGiam = x.TongPhaiNop - x.TienMienGiam,
        GhiChu = x.TienMienGiam > 0 ? "Có miễn giảm" : "Không miễn giảm"
    });

    return Ok(new
    {
        TongHop = tongHop ?? new
        {
            TongSinhVien = 0,
            TongPhaiThu = 0m,
            TongMienGiam = 0m,
            TongDaThu = 0m,
            TongConNo = 0m
        },
        DanhSach = result
    });
}
[HttpGet("thanh-toan")]
public async Task<IActionResult> ThanhToan(string maHocKy)
{
    var data = await (
        from cn in _dbContext.CongNo
        join sv in _dbContext.SinhVien on cn.MaSV equals sv.MaSV
        where cn.MaHocKy == maHocKy
        select new
        {
            maSV = cn.MaSV,
            hoTen = sv.HoTen,
            ngaySinh = sv.NgaySinh,
            lop = sv.MaLopCN, // CHỈ LẤY MÃ LỚP
            soTinChi = _dbContext.CongNoChiTiet
                .Where(ct => ct.MaCongNo == cn.MaCongNo && ct.LoaiDong == "HP_TINCHI")
                .Sum(ct => (int?)ct.SoLuong) ?? 0,
            thanhTien = cn.TongPhaiNop,
            mienGiam = cn.TienMienGiam,
            daThanhToan = cn.TongDaNop,
            conNo = cn.ConNo
        }
    ).ToListAsync();


    return Ok(data);
}


}