import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { host, type AppInfo, type CaseState, type HostEvents, type LightingLibrary, type LightingState, type NowPlaying, type PcReading, type Settings, type SleepState } from './bridge.ts';

interface Store {
  settings: Settings;
  app: AppInfo;
  caseState: CaseState;
  setCaseState: (state: CaseState) => void;
  lighting: LightingState | null;
  setLighting: (library: LightingLibrary) => void;
  reloadLighting: () => void;
  update: (patch: Partial<Settings>) => void;
  setSettings: (settings: Settings) => void;
  setApp: (patch: Partial<AppInfo>) => void;
}

const StoreContext = createContext<Store | null>(null);
const offline: CaseState = { available: false, lightsOff: false, screensOff: false, lightDevices: [], screenDevices: [] };

export function StoreProvider({ children, fallback }: { children: ReactNode; fallback: ReactNode }) {
  const [state, setState] = useState<{ settings: Settings; app: AppInfo } | null>(null);
  const [caseState, setCaseState] = useState<CaseState>(offline);
  const [lighting, setLightingState] = useState<LightingState | null>(null);
  const setLighting = useCallback((library: LightingLibrary) => setLightingState((current) => current && { ...current, ...library }), []);
  const reloadLighting = useCallback(() => void host.call('lighting.get').then(setLightingState, () => setLightingState(null)), []);

  useEffect(() => {
    host.call('state.get').then(setState);
    host.call('case.get').then(setCaseState, () => setCaseState(offline));
    reloadLighting();
    const stopCase = host.on('case', setCaseState);
    const stopLighting = host.on('lighting', setLighting);
    return () => {
      stopCase();
      stopLighting();
    };
  }, []);

  const update = useCallback((patch: Partial<Settings>) => {
    setState((current) => current && { ...current, settings: { ...current.settings, ...patch } });
    host.call('settings.set', patch);
  }, []);
  const setSettings = useCallback((settings: Settings) => setState((current) => current && { ...current, settings }), []);
  const setApp = useCallback((patch: Partial<AppInfo>) => setState((current) => current && { ...current, app: { ...current.app, ...patch } }), []);

  const value = useMemo(
    () => state && { ...state, caseState, setCaseState, lighting, setLighting, reloadLighting, update, setSettings, setApp },
    [state, caseState, lighting, setLighting, reloadLighting, update, setSettings, setApp],
  );

  if (!value) return fallback;
  return <StoreContext.Provider value={value}>{children}</StoreContext.Provider>;
}

export function useStore() {
  const store = useContext(StoreContext);
  if (!store) throw new Error('useStore needs a StoreProvider');
  return store;
}

export function useHostEvent<K extends keyof HostEvents>(event: K): HostEvents[K] | undefined {
  const [value, setValue] = useState<HostEvents[K]>();
  useEffect(() => host.on(event, setValue), [event]);
  return value;
}

export function useNowPlaying(): NowPlaying | null | undefined {
  return useHostEvent('nowPlaying');
}

export function usePc(): PcReading | undefined {
  return useHostEvent('pc');
}

export function useSleep(): [SleepState, (state: SleepState) => void] {
  const [sleep, setSleep] = useState<SleepState>({ until: null });
  useEffect(() => host.on('sleep', setSleep), []);
  return [sleep, setSleep];
}
