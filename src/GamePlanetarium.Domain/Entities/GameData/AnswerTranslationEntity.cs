using System.ComponentModel.DataAnnotations;

namespace GamePlanetarium.Domain.Entities.GameData;

public class AnswerTranslationEntity
{
    [Key]
    public int Id { get; set; }
    [Required]
    public int AnswerId { get; set; }
    [Required, MaxLength(16)]
    public string LanguageCode { get; set; } = null!;
    [Required(ErrorMessage = "Відповідь повинна мати текст!"),
     StringLength(1024, MinimumLength = 2, ErrorMessage = "Довжина відповіді не має перевищувати 1024 символів!")]
    public string AnswerText { get; set; } = null!;

    public AnswerEntity Answer { get; set; } = null!;
}
