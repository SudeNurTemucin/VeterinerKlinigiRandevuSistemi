using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VeterinerKlinigiRandevuSistemi.Services;

namespace VeterinerKlinigiRandevuSistemi.ViewModels;

// Formdan sadece Teshis, Tedavi, Notlar gelir. Randevu Id'si URL'den alınır ve servis sahipliği kontrol eder.
public class MuayeneNotuFormViewModel
{
    [Required(ErrorMessage = "Teşhis zorunludur.")]
    [StringLength(500, ErrorMessage = "Teşhis en fazla 500 karakter olabilir.")]
    [Display(Name = "Teşhis")]
    public string Teshis { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Tedavi en fazla 1000 karakter olabilir.")]
    [Display(Name = "Uygulanan Tedavi / Reçete")]
    public string? Tedavi { get; set; }

    [StringLength(1000, ErrorMessage = "Notlar en fazla 1000 karakter olabilir.")]
    [Display(Name = "Ek Notlar / Öneriler")]
    public string? Notlar { get; set; }

    [ValidateNever]
    public RandevuDetayi Randevu { get; set; } = null!;
}