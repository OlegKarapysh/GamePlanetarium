using System.ComponentModel.DataAnnotations;

namespace GamePlanetarium.Domain.Entities.GameData;

public class QuestionTranslationEntity
{
    [Key]
    public int Id { get; set; }
    [Required]
    public int QuestionId { get; set; }
    [Required, MaxLength(16)]
    public string LanguageCode { get; set; } = null!;
    [Required(ErrorMessage = "Питання повинно мати текст!"),
     StringLength(1024, MinimumLength = 2, ErrorMessage = "Довжина питання повинна бути від 2 до 1024 символів!")]
    public string QuestionText { get; set; } = null!;
    [Required]
    public int QuestionImageId { get; set; }

    public QuestionEntity Question { get; set; } = null!;
    public QuestionImageEntity QuestionImage { get; set; } = null!;
}
