using System.ComponentModel.DataAnnotations;
using VeterinerKlinigiRandevuSistemi.ViewModels;

namespace VeterinerKlinigiRandevuSistemi.Dtos;

// API'nin döndürdüğü evcil hayvan.
public record EvcilHayvanDto(
    int Id,
    string Ad,
    string Tur,
    string? Irk,
    DateOnly DogumTarihi,
    decimal Kilo,
    string? FotografUrl);

// API'ye evcil hayvan eklemek için gönderilen veri
// istemci JSON'a "sahipId" eklese bile bu sınıfta öyle bir alan olmadığı için yok sayılır.
public class EvcilHayvanKaydetDto : IValidatableObject
{
    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Irk en fazla 50 karakter olabilir.")]
    public string? Irk { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    public DateOnly? DogumTarihi { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.01, 500, ErrorMessage = "Kilo 0,01 ile 500 kg arasında olmalıdır.")]
    public decimal? Kilo { get; set; }

    // MVC formundaki kuralların aynısı
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!EvcilHayvanFormViewModel.Turler.Contains(Tur))
        {
            yield return new ValidationResult(
                $"Tür şunlardan biri olmalıdır: {string.Join(", ", EvcilHayvanFormViewModel.Turler)}",
                new[] { nameof(Tur) });
        }

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (DogumTarihi > bugun)
        {
            yield return new ValidationResult("Doğum tarihi gelecekte olamaz.", new[] { nameof(DogumTarihi) });
        }
        else if (DogumTarihi < bugun.AddYears(-50))
        {
            yield return new ValidationResult("Doğum tarihi 50 yıldan eski olamaz.", new[] { nameof(DogumTarihi) });
        }
    }
}