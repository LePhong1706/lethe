using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThuHocPhi.Infrastructure.Data; // Giả sử DbContext ở namespace này
using ThuHocPhi.Web.Models; // Namespace của ViewModel
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ThuHocPhi.Web.Controllers;

[Authorize(Roles = "PhongTaiChinh")]
public sealed class AccountingController : Controller
{
private readonly ThuHocPhiDbContext _context;

    public AccountingController(ThuHocPhiDbContext context)
{
    _context = context;
}


    public IActionResult Index()
    {
        return RedirectToAction(nameof(Dashboard));
    }

    public async Task<IActionResult> Dashboard()
{
    
    return View();
}


    // Các action khác giữ nguyên
    public IActionResult MienGiam()
    {
        return View();
    }

    public IActionResult HocBong()
    {
        return View();
    }

    public IActionResult ThanhToanSinhVien()
    {
        return View();
    }
}