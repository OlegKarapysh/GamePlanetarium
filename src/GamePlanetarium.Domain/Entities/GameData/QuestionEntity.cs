using System.ComponentModel.DataAnnotations;
using GamePlanetarium.Domain.Game;

namespace GamePlanetarium.Domain.Entities.GameData;

public class QuestionEntity
{
    [Key]
    public int Id { get; set; }
    [Required, Range(1, GameObservable.QuestionsCount)]
    public int QuestionNumber { get; set; }

    public ICollection<AnswerEntity> Answers { get; set; } = new List<AnswerEntity>();
    public ICollection<QuestionTranslationEntity> Translations { get; set; } = new List<QuestionTranslationEntity>();
}
