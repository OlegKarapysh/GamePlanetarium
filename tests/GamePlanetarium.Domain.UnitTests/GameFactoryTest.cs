using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.Game;
using GamePlanetarium.Domain.GameSeeds;
using GamePlanetarium.Domain.Question;

namespace GamePlanetarium.Domain.UnitTests;

public class GameFactoryTest
{
    private static QuestionImage[] CreateStubImages(int count)
    {
        return Enumerable.Range(1, count)
            .Select(i => new QuestionImage($"{i}.png", new byte[] { (byte)i }, new byte[] { (byte)(i + 100) }))
            .ToArray();
    }

    [Fact]
    public void DefaultSeeds_ShouldContainExpectedQuestionsAndAnswersCount()
    {
        var ukrSeed = new QuestionsSeedUkr();
        var engSeed = new QuestionsSeedEng();
        var defaultCorrectAnswers = QuestionsSeed.DefaultCorrectAnswers;

        ukrSeed.QuestionsText.Should()!.HaveCount(GameObservable.QuestionsCount);
        engSeed.QuestionsText.Should()!.HaveCount(GameObservable.QuestionsCount);
        defaultCorrectAnswers.Should()!.HaveCount(GameObservable.QuestionsCount);

        foreach (var item in ukrSeed.QuestionsText.Concat(engSeed.QuestionsText))
        {
            item.QuestionText.Should()!.NotBeNullOrWhiteSpace();
            item.AnswersText.Should()!.HaveCount(Question.Question.AnswersCount);
            item.AnswersText.Should()!.OnlyContain(a => !string.IsNullOrWhiteSpace(a));
        }

        defaultCorrectAnswers.Should()!.OnlyContain(a => a.Length > 0);
    }

    [Fact]
    public void GetGameBySeed_ShouldCreateAllQuestionsAndSupportMultipleCorrectAnswers()
    {
        var factory = new GameFactory(
            new QuestionTextSeed(new QuestionsSeedUkr().QuestionsText),
            CreateStubImages(GameObservable.QuestionsCount),
            QuestionsSeed.DefaultCorrectAnswers);

        var game = factory.GetGameBySeed();
        var question12 = game.Questions[11];

        game.Questions.Should()!.HaveCount(GameObservable.QuestionsCount);
        question12.CheckIfCorrect(question12.Answers[(int)Answers.First]).Should()!.BeTrue();
        question12.CheckIfCorrect(question12.Answers[(int)Answers.Second]).Should()!.BeTrue();
        question12.CheckIfCorrect(question12.Answers[(int)Answers.Third]).Should()!.BeTrue();
        game.GetAllCorrectAnswers()[11].Should()!.Equal(Answers.First, Answers.Second, Answers.Third);
    }

    [Fact]
    public void CreatingGameFactory_ShouldThrowException_WhenSeedCountsDoNotMatchQuestionsCount()
    {
        var textSeed = new QuestionTextSeed(new QuestionsSeedUkr().QuestionsText);
        var validImages = CreateStubImages(GameObservable.QuestionsCount);
        var shortImages = CreateStubImages(GameObservable.QuestionsCount - 1);
        var shortAnswers = QuestionsSeed.DefaultCorrectAnswers.Take(GameObservable.QuestionsCount - 1).ToArray();

        var createWithShortImages = () => new GameFactory(textSeed, shortImages, QuestionsSeed.DefaultCorrectAnswers);
        var createWithShortAnswers = () => new GameFactory(textSeed, validImages, shortAnswers);

        createWithShortImages.Should()!.Throw<ArgumentException>();
        createWithShortAnswers.Should()!.Throw<ArgumentException>();
    }

    [Fact]
    public void GetGameBySeed_ShouldAttachOnGameEndedHandler()
    {
        var endedRaised = false;
        var factory = new GameFactory(
            new QuestionTextSeed(new QuestionsSeedEng().QuestionsText),
            CreateStubImages(GameObservable.QuestionsCount),
            QuestionsSeed.DefaultCorrectAnswers)
        {
            OnGameEnded = (_, _) => endedRaised = true
        };

        var game = factory.GetGameBySeed();
        for (byte i = 0; i < GameObservable.QuestionsCount; i++)
        {
            game.TryAnswerQuestion(i, QuestionsSeed.DefaultCorrectAnswers[i][0]).Should()!.BeTrue();
        }

        game.IsGameEnded.Should()!.BeTrue();
        endedRaised.Should()!.BeTrue();
    }
}
