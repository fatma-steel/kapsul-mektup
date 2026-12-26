using System.ComponentModel.DataAnnotations;

namespace KapsulMektup.Models;

public class LetterFormModel
{
    [Required(ErrorMessage = "Adınızı yazın.")]
    [StringLength(Letter.SenderNameMaxLength, ErrorMessage = "Ad en fazla {1} karakter olabilir.")]
    [Display(Name = "Gönderen")]
    public string SenderName { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yazın.")]
    [StringLength(Letter.EmailMaxLength, ErrorMessage = "E-posta en fazla {1} karakter olabilir.")]
    [Display(Name = "Alıcı e-postası (isteğe bağlı)")]
    public string? RecipientEmail { get; set; }

    [Required(ErrorMessage = "Mektuba bir başlık verin.")]
    [StringLength(Letter.TitleMaxLength, ErrorMessage = "Başlık en fazla {1} karakter olabilir.")]
    [Display(Name = "Başlık")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mektup boş olamaz.")]
    [StringLength(Letter.BodyMaxLength, ErrorMessage = "Mektup en fazla {1} karakter olabilir.")]
    [Display(Name = "Mektup")]
    public string Body { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açılış tarihini seçin.")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Açılış zamanı (Türkiye saati)")]
    public DateTime? UnlockAtLocal { get; set; }
}
