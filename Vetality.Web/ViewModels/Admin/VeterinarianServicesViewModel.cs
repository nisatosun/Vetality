using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Vetality.Web.ViewModels.Admin;

// Service assignment page of one veterinarian (F5, D119). Only the checked ids are read from the form.
public class VeterinarianServicesViewModel
{
    public List<int> ServiceIds { get; set; } = [];

    [BindNever] public int VeterinarianId { get; set; }
    [BindNever] public string VeterinarianName { get; set; } = string.Empty;
    [BindNever] public string Specialties { get; set; } = string.Empty;
    [BindNever] public List<ServiceViewModel> Services { get; set; } = [];   // active ones
}
