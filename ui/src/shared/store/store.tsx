import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { host, type AppInfo, type CaseState, type HostEvents, type LightingLibrary, type LightingState, type NowPlaying, type PcReading, type Settings, type SleepState } from '../bridge/bridge.ts';
import { changedKeys, describeChange, pick, type Change } from './history.ts';
import { endPreview } from '../bridge/livePreview.ts';

export interface Toast {
  id: number;
  message: string;
  canUndo: boolean;
}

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
  toast: Toast | null;
  dismissToast: () => void;
  undoLabel: string | null;
  undo: () => void;
  revertCount: number;
  revert: () => void;
}

const StoreContext = createContext<Store | null>(null);
const LiveContext = createContext<Live | null>(null);
const offline: CaseState = { available: false, lightsOff: false, screensOff: false, lightDevices: [], screenDevices: [] };

export function StoreProvider({ children, fallback }: { children: ReactNode; fallback: ReactNode }) {
  const [state, setState] = useState<{ settings: Settings; app: AppInfo } | null>(null);
  const [caseState, setCaseState] = useState<CaseState>(offline);
  const [lighting, setLightingState] = useState<LightingState | null>(null);
  const [saveError, setSaveError] = useState('');
  const [toast, setToast] = useState<Toast | null>(null);
  const [undoLabel, setUndoLabel] = useState<string | null>(null);
  const saving = useRef(0);
  const changes = useRef<Change[]>([]);
  const toastId = useRef(0);
  const latest = useRef<Settings | null>(null);
  const opened = useRef<Settings | null>(null);
  latest.current = state?.settings ?? null;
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
    host.call('state.get').then((first) => {
      opened.current = structuredClone(first.settings);
      setState(first);
    });
    host.call('case.get').then(setCaseState, () => setCaseState(offline));
    reloadLighting();
    const refresh = () => void refreshDevices();
    window.addEventListener('focus', refresh);
    const stopCase = host.on('case', setCaseState);
    const stopLighting = host.on('lighting', setLighting);
    const stopSettings = host.on('settings', (settings) => {
      if (saving.current === 0) setState((current) => current && { ...current, settings });
    });
    return () => {
      window.removeEventListener('focus', refresh);
      stopCase();
      stopLighting();
      stopSettings();
    };
  }, []);

  const save = useCallback((patch: Partial<Settings>) => {
    latest.current = latest.current && { ...latest.current, ...patch };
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
          changes.current = [];
          setUndoLabel(null);
          return host.call('state.get').then(setState);
        },
      )
      .finally(() => (saving.current -= 1));
  }, []);

  const record = useCallback((current: Settings, patch: Partial<Settings>, keys: (keyof Settings)[], label: string, message: string) => {
    const at = Date.now();
    const last = changes.current.at(-1);
    const sameKeys = last && Object.keys(last.before).join() === keys.join();
    if (last && sameKeys && at - last.at < 1500) changes.current[changes.current.length - 1] = { ...last, label, after: pick(patch, keys), at };
    else changes.current = [...changes.current.slice(-29), { label, before: pick(current, keys), after: pick(patch, keys), at }];
    setUndoLabel(changes.current.at(-1)!.label);
    setToast({ id: ++toastId.current, message, canUndo: true });
  }, []);

  const update = useCallback(
    (patch: Partial<Settings>) => {
      const current = latest.current!;
      const keys = changedKeys(current, patch);
      if (keys.length > 0) {
        const label = describeChange(current, patch, keys);
        record(current, patch, keys, label, `Changed ${label}`);
      }
      endPreview(false);
      save(patch);
    },
    [save, record],
  );

  const undo = useCallback(() => {
    const entry = changes.current.pop();
    if (!entry) return;
    setUndoLabel(changes.current.at(-1)?.label ?? null);
    setToast({ id: ++toastId.current, message: `Undid ${entry.label}`, canUndo: false });
    save(entry.before);
  }, [save]);

  const revert = useCallback(() => {
    const current = latest.current!;
    const keys = changedKeys(current, opened.current!);
    if (keys.length === 0) return;
    record(current, opened.current!, keys, 'everything since this window opened', 'Reverted to how it was when this window opened');
    save(pick(opened.current!, keys));
  }, [save, record]);

  const dismissToast = useCallback(() => setToast(null), []);
  const dismissSaveError = useCallback(() => setSaveError(''), []);
  const setSettings = useCallback((settings: Settings) => setState((current) => current && { ...current, settings }), []);
  const setApp = useCallback((patch: Partial<AppInfo>) => setState((current) => current && { ...current, app: { ...current.app, ...patch } }), []);

  const revertCount = useMemo(() => (state && opened.current ? changedKeys(state.settings, opened.current).length : 0), [state?.settings]);
  const value = useMemo(
    () => state && { ...state, update, setSettings, setApp, refreshDevices, saveError, dismissSaveError, toast, dismissToast, undoLabel, undo, revertCount, revert },
    [state, update, setSettings, setApp, refreshDevices, saveError, dismissSaveError, toast, dismissToast, undoLabel, undo, revertCount, revert],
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
