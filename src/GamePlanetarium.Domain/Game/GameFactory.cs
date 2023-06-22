using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.GameSeeds;
using GamePlanetarium.Domain.Question;

namespace GamePlanetarium.Domain.Game;

public class GameFactory : IGameFactory
{
    public QuestionTextSeed QuestionTextSeed { get; }
    public QuestionImage[] QuestionImages { get; }
    public Answers[][] CorrectAnswers { get; }
    public EventHandler? OnGameEnded { get; set; }

    public GameFactory(QuestionTextSeed questionTextSeed,
        QuestionImage[] questionImages, Answers[] correctAnswers)
        : this(questionTextSeed, questionImages, correctAnswers.Select(a => new[] { a }).ToArray())
    {
    }

    public GameFactory(QuestionTextSeed questionTextSeed,
        QuestionImage[] questionImages, Answers[][] correctAnswers)
    {
        if (questionTextSeed.Data.Length != GameObservable.QuestionsCount ||
            questionImages.Length != GameObservable.QuestionsCount ||
            correctAnswers.Length != GameObservable.QuestionsCount)
        {
            throw new ArgumentException("Number of seed data must correspond to QuestionsCount of game!");
        }
        QuestionTextSeed = questionTextSeed;
        QuestionImages = questionImages;
        CorrectAnswers = correctAnswers;
    }

    public GameObservable GetGameBySeed()
    {
        var questions = new IQuestion[GameObservable.QuestionsCount];
        for (int i = 0; i < GameObservable.QuestionsCount; i++)
        {
            questions[i] = new SingleAnswerQuestion(QuestionTextSeed.Data[i].QuestionText,
                new Answer.Answer[]
                {
                    new(QuestionTextSeed.Data[i].AnswersText[0], Answers.First,
                        CorrectAnswers[i].Contains(Answers.First)),
                    new(QuestionTextSeed.Data[i].AnswersText[1], Answers.Second,
                        CorrectAnswers[i].Contains(Answers.Second)),
                    new(QuestionTextSeed.Data[i].AnswersText[2], Answers.Third,
                        CorrectAnswers[i].Contains(Answers.Third)),
                }, QuestionImages[i]);
        }

        var game = new GameObservable(questions);
        if (OnGameEnded is not null)
        {
            game.GameEnded += OnGameEnded;
        }
        return game;
    }
}
