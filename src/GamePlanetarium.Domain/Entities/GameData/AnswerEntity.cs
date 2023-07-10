using System.ComponentModel.DataAnnotations;

namespace GamePlanetarium.Domain.Entities.GameData;

public class AnswerEntity
{
    [Key]
    public int Id { get; set; }
    [Required]
    public int QuestionId { get; set; }
    [Required]
    public bool IsCorrect { get; set; }
    [Required]
    public int AnswerOrder { get; set; }

    public QuestionEntity Question { get; set; } = null!;
    public ICollection<AnswerTranslationEntity> Translations { get; set; } = new List<AnswerTranslationEntity>();
}
