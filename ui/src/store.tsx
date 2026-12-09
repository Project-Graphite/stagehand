import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { host, type AppInfo, type CaseState, type HostEvents, type LightingLibrary, type LightingState, type NowPlaying, type PcReading, type Settings, type SleepState } from './bridge.ts';

interface Live {
  caseState: CaseState;
  setCaseState: (state: CaseState) => void;
  lighting: LightingState | null;
  setLighting: (library: LightingLibrary) => void;
  reloadLighting: () => void;
}

interface Store {
  settings: Settings;
  app: AppInfo;
  update: (patch: Partial<Settings>) => void;
  setSettings: (settings: Settings) => void;
  setApp: (patch: Partial<AppInfo>) => void;
  refreshDevices: () => Promise<void>;
  saveError: string;
  dismissSaveError: () => void;
}

const StoreContext = createContext<Store | null>(null);
const LiveContext = createContext<Live | null>(null);
const offline: CaseState = { available: false, lightsOff: false, screensOff: false, lightDevices: [], screenDevices: [] };

export function StoreProvider({ children, fallback }: { children: ReactNode; fallback: ReactNode }) {
  const [state, setState] = useState<{ settings: Settings; app: AppInfo } | null>(null);
  const [caseState, setCaseState] = useState<CaseState>(offline);
  const [lighting, setLightingState] = useState<LightingState | null>(null);
  const [saveError, setSaveError] = useState('');
  const saving = useRef(0);
  const setLighting = useCallback((library: LightingLibrary) => setLightingState((current) => current && { ...current, ...library }), []);
  const reloadLighting = useCallback(() => void host.call('lighting.get').then(setLightingState, () => setLightingState(null)), []);

  const refreshDevices = useCallback(
    () =>
      host.call('state.get').then(({ app: { keyboard, micLights, hasMic } }) =>
        setState((current) => current && (current.app.keyboard === keyboard && current.app.micLights === micLights && current.app.hasMic === hasMic ? current : { ...current, app: { ...current.app, keyboard, micLights, hasMic } })),
      ),
    [],
  );

  useEffect(() => {
    host.call('state.get').then(setState);
    host.call('case.get').then(setCaseState, () => setCaseState(offline));
    reloadLighting();
    const refresh = () => void refreshDevices();
    window.addEventListener('focus', refresh);
    const stopCase = host.on('case', setCaseState);
    const stopLighting = host.on('lighting', setLighting);
    return () => {
      window.removeEventListener('focus', refresh);
      stopCase();
      stopLighting();
    };
  }, []);

  const update = useCallback((patch: Partial<Settings>) => {
    setState((current) => current && { ...current, settings: { ...current.settings, ...patch } });
    saving.current += 1;
    host
      .call('settings.set', patch)
      .then(
        (settings) => {
          if (saving.current === 1) setState((current) => current && { ...current, settings });
        },
        (failure: Error) => {
          setSaveError(failure.message);
          return host.call('state.get').then(setState);
        },
      )
      .finally(() => (saving.current -= 1));
  }, []);
  const dismissSaveError = useCallback(() => setSaveError(''), []);
  const setSettings = useCallback((settings: Settings) => setState((current) => current && { ...current, settings }), []);
  const setApp = useCallback((patch: Partial<AppInfo>) => setState((current) => current && { ...current, app: { ...current.app, ...patch } }), []);

  const value = useMemo(
    () => state && { ...state, update, setSettings, setApp, refreshDevices, saveError, dismissSaveError },
    [state, update, setSettings, setApp, refreshDevices, saveError, dismissSaveError],
  );
  const live = useMemo(() => ({ caseState, setCaseState, lighting, setLighting, reloadLighting }), [caseState, lighting, setLighting, reloadLighting]);

  if (!value) return fallback;
  return (
    <StoreContext.Provider value={value}>
      <LiveContext.Provider value={live}>{children}</LiveContext.Provider>
    </StoreContext.Provider>
  );
}

export function useStore() {
  const store = useContext(StoreContext);
  if (!store) throw new Error('useStore needs a StoreProvider');
  return store;
}

export function useLive() {
  const live = useContext(LiveContext);
  if (!live) throw new Error('useLive needs a StoreProvider');
  return live;
}

export function useHostEvent<K extends keyof HostEvents>(event: K): HostEvents[K] | undefined {
  const [value, setValue] = useState<HostEvents[K]>();
  useEffect(() => host.on(event, (next) => setValue((current) => (JSON.stringify(current) === JSON.stringify(next) ? current : next))), [event]);
  return value;
}

let pcWatchers = 0;

export function useNowPlaying(): NowPlaying | null | undefined {
  return useHostEvent('nowPlaying');
}

export function usePc(): PcReading | undefined {
  useEffect(() => {
    if (pcWatchers++ === 0) host.call('pc.watch', { on: true });
    return () => {
      if (--pcWatchers === 0) host.call('pc.watch', { on: false });
    };
  }, []);
  return useHostEvent('pc');
}

export function useSleep(): [SleepState, (state: SleepState) => void] {
  const [sleep, setSleep] = useState<SleepState>({ until: null });
  useEffect(() => host.on('sleep', setSleep), []);
  return [sleep, setSleep];
}
