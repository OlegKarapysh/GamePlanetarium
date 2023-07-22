using System;
using System.Windows;
using GamePlanetarium.Services;

namespace GamePlanetarium.ViewModels;

public class InfoWindowViewModel : ViewModelBase
{
    public enum MessageType
    {
        IncorrectAnswer = 0,
        GameVictory = 1
    }

    public string Message
    {
        get => _message;
        set
        {
            _message = value;
            OnPropertyChanged();
        }
    }
    public string InfoImageSource
    {
        get => _infoImageSource;
        set
        {
            _infoImageSource = value;
            OnPropertyChanged();
        }
    }
    public int ImageColumn { get; }
    public HorizontalAlignment ImageHorizontalAlignment { get; }
    public int MessageColumn { get; }
    public int MessageRow { get; }
    public int MessageRowSpan { get; }

    private static readonly string[] MessageKeysByType =
    {
        "IncorrectAnswerMessage",
        "GameVictoryMessage"
    };
    private static readonly string[] InfoImageSourcesByType =
    {
        "pack://application:,,,/GamePlanetarium;component/Images/thinking_emoji.png",
        "pack://application:,,,/GamePlanetarium;component/Images/victory_emoji.png"
    };
    private string _message = null!;
    private string _infoImageSource = null!;

    public InfoWindowViewModel(MessageType type, LocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type));
        }

        var typeInt = (int)type;
        Message = localization[MessageKeysByType[typeInt]];
        InfoImageSource = InfoImageSourcesByType[typeInt];
        if (type == MessageType.IncorrectAnswer)
        {
            ImageColumn = 0;
            ImageHorizontalAlignment = HorizontalAlignment.Left;
            MessageColumn = 1;
            MessageRow = 1;
            MessageRowSpan = 1;
        }
        else
        {
            ImageColumn = 2;
            ImageHorizontalAlignment = HorizontalAlignment.Right;
            MessageColumn = 0;
            MessageRow = 0;
            MessageRowSpan = 2;
        }
    }
}
