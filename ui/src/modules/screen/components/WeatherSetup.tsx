import { Button, TextField, Toggle } from '../../../shared/components/ui/index.ts';
import { useState } from 'react';
import { host, type CityResult } from '../../../shared/bridge/bridge.ts';
import { fav } from '../../../shared/utils/favourites.ts';
import { useStore } from '../../../shared/store/store.tsx';

export function WeatherSetup() {
  const { settings, update } = useStore();
  const [query, setQuery] = useState('');
  const [results, setResults] = useState<CityResult[] | null>(null);
  const [error, setError] = useState('');

  const search = async () => {
    if (!query.trim()) return;
    setError('');
    try {
      setResults(await host.call('weather.search', { query: query.trim() }));
    } catch {
      setResults(null);
      setError("Couldn't reach Open-Meteo. Check your connection and try again.");
    }
  };

  return (
    <div className="grid gap-3">
      <p className="text-small text-muted">{settings.WeatherCity ? `Showing the weather for ${settings.WeatherCity}.` : 'Weather stays off until you choose a city.'}</p>
      <div className="flex items-end gap-2">
        <div className="min-w-0 flex-1">
          <TextField label="Search for a city" onChange={(event) => setQuery(event.target.value)} onKeyDown={(event) => event.key === 'Enter' && search()} value={query} />
        </div>
        <Button variant="secondary" onClick={search}>
          Search
        </Button>
      </div>
      {error && <p className="text-small text-danger">{error}</p>}
      {results && results.length === 0 && <p className="text-small text-muted">No city found.</p>}
      {results && results.length > 0 && (
        <div className="grid gap-1">
          {results.map((city) => (
            <Button
              key={`${city.latitude},${city.longitude}`}
              variant="text"
              onClick={() => {
                update({ WeatherCity: city.label, WeatherLatitude: city.latitude, WeatherLongitude: city.longitude });
                setResults(null);
                setQuery('');
              }}
            >
              {city.label}
            </Button>
          ))}
        </div>
      )}
      <Toggle checked={settings.WeatherFahrenheit} favourite={fav.setting('WeatherFahrenheit')} label="Show °F instead of °C" onChange={(WeatherFahrenheit) => update({ WeatherFahrenheit })} />
      <p className="text-small text-muted">
        Privacy: the weather comes from Open-Meteo (open-meteo.com), which needs no account or key. Searching sends only the city name you type. While a scene shows the weather, Stagehand sends only that city's coordinates, about every 15 minutes. Nothing else leaves your PC, and nothing is sent while no scene shows it.
      </p>
    </div>
  );
}
