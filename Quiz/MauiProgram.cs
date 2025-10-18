using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using Quiz.Services;
using Quiz.Services.Interfaces;
using Quiz.ViewModels;
using Quiz.Views;

namespace Quiz
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });
            // Services
        builder.Services.AddSingleton<DatabaseService>();
            builder.Services.AddSingleton<DocxParserService>();
            builder.Services.AddSingleton<QuizInitializationService>();

            // ViewModels
            builder.Services.AddSingleton<MainPageViewModel>();
            builder.Services.AddTransient<QuestionPageViewModel>();
            builder.Services.AddTransient<ResultPageViewModel>();

            // Pages
            builder.Services.AddSingleton<MainPage>();
            builder.Services.AddTransient<QuestionPage>();
            builder.Services.AddTransient<ResultPage>();



            builder.Services.AddScoped<IQuizDatabase, QuizDatabase>();


#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
