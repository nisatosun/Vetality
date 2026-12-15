using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.ViewModels;

namespace Vetality.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    // Page for an error response without a body, e.g. NotFound() (D115; UseStatusCodePagesWithReExecute in Program.cs).
    // The response keeps its original status code. No [HttpGet]: a failed POST is re-executed as a POST.
    // The 404 text does not say whether the record exists (D14).
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Status([FromRoute] int id)
    {
        (ViewData["Title"], ViewData["Message"]) = id switch
        {
            400 => ("Geçersiz İstek", "İstek işlenemedi. Sayfayı yenileyip yeniden deneyin."),
            404 => ("Sayfa Bulunamadı", "Aradığınız sayfa veya kayıt bulunamadı."),
            405 => ("Bu Adres Açılamıyor", "Bu adres doğrudan açılamaz. Menüden devam edin."),
            _ => ("Bir Hata Oluştu", "İşlem tamamlanamadı. Lütfen daha sonra yeniden deneyin.")
        };
        return View();
    }
}
