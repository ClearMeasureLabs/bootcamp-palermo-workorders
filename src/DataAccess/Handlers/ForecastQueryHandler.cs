using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using MediatR;

namespace ClearMeasure.Bootcamp.DataAccess.Handlers;

public class ForecastQueryHandler(TimeProvider time) : IRequestHandler<ForecastQuery, WeatherForecast[]>
{
    private static readonly string[] Summaries =
    [
        "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
    ];

    public Task<WeatherForecast[]> Handle(ForecastQuery request, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow().DateTime;
        WeatherForecast[] forecasts =
        [
            .. Enumerable.Range(1, 5).Select(i => new WeatherForecast
            {
                Date = now.AddDays(i),
                Summary = Summaries[Random.Shared.Next(Summaries.Length)],
                TemperatureC = Random.Shared.Next(-20, 55)
            })
        ];

        return Task.FromResult(forecasts);
    }
}