using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Vetality.Web.Services;
using Vetality.Web.ViewModels;

namespace Vetality.Web.Controllers;

public class HomeController(IAppointmentService appointmentService, IClinicService clinicService) : Controller
{
    // Public page (D112). Only reads data that is meant for visitors: active services, hours, contact (F1, F2).
    public async Task<IActionResult> Index()
    {
        var services = await appointmentService.GetBookableServicesAsync();
        var clinic = await clinicService.GetInfoAsync();
        var workingHours = await clinicService.GetWorkingHoursAsync();

        return View(new HomeViewModel
        {
            Services = services.Select(s => new HomeService(s.Name, s.Description, s.DurationMinutes, s.Price)).ToList(),
            WorkingHours = workingHours.Select(h => new HomeWorkingHour(h.DayOfWeek, h.IsClosed, h.OpenTime, h.CloseTime)).ToList(),
            ClinicName = clinic.Name,
            Address = clinic.Address,
            Phone = clinic.Phone,
            Email = clinic.Email,
            Description = clinic.Description
        });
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
