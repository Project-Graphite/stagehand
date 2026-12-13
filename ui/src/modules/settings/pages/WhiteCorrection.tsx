import { Button, Note, Section, Toggle } from '../../../shared/components/ui/index.ts';
import { useEffect, useRef, useState, type ReactNode } from 'react';
import { host, type DeviceWhite, type LightCorrection, type Settings } from '../../../shared/bridge/bridge.ts';
import { CorrectionRows, isCorrected, noCorrection } from '../../../shared/components/Controls.tsx';
import { preview } from '../../../shared/bridge/livePreview.ts';
import { useLive, useStore } from '../../../shared/store/store.tsx';

function ShowWhite({ device, description = 'Lights it in plain white so you can compare it with the case while you adjust. Turns off when you leave this tab.' }: { device: Settings['WhitePreview']; description?: string }) {
  const { settings, update } = useStore();
  return <Toggle checked={settings.WhitePreview === device} description={description} label="Show white" onChange={(on) => update({ WhitePreview: on ? device : '' })} />;
}

function WhiteSection({ title, description, light, onChange, onPreview, children }: { title: string; description?: string; light: LightCorrection; onChange: (patch: Partial<LightCorrection>) => void; onPreview?: (patch: Partial<LightCorrection>) => void; children?: ReactNode }) {
  return (
    <Section
      title={title}
      description={description}
      action={
        <Button disabled={!isCorrected(light)} onClick={() => onChange(noCorrection)} size="small" variant="text">
          Reset
        </Button>
      }
    >
      {children}
      <CorrectionRows device={title} light={light} onChange={onChange} onPreview={onPreview} />
    </Section>
  );
}

function CaseWhite({ calibration }: { calibration: DeviceWhite[] }) {
  const { settings, update } = useStore();
  const { caseState } = useLive();
  const legacy = settings.CaseWhite.length === 0 && settings.CalibrateWhite;
  const whiteOf = (id: string): LightCorrection => settings.CaseWhite.find((white) => white.Id === id) ?? (legacy ? calibration.find((white) => white.Id === id) : undefined) ?? noCorrection;
  const save = (whites: DeviceWhite[]) => update({ CaseWhite: whites.filter(isCorrected), CalibrateWhite: false });
  const change = (id: string, patch: Partial<LightCorrection>) => save(caseState.lightDevices.map((device) => ({ ...whiteOf(device.id), ...(device.id === id ? patch : {}), Id: device.id })));

  return (
    <>
      <Section
        title="Case"
        description="Each lighting device in the case, so white looks the same on all of them. A profile's own colour correction still applies on top."
        action={
          <Button disabled={calibration.length === 0} onClick={() => save(calibration)} size="small" variant="text">
            Use Stagehand's calibration
          </Button>
        }
      >
        <ShowWhite description="Lights the whole case in plain white while you adjust. Effects pause and come back when you turn it off or leave this tab." device="Case" />
      </Section>
      {caseState.lightDevices.map((device) => (
        <WhiteSection key={device.id} light={whiteOf(device.id)} onChange={(patch) => change(device.id, patch)} title={device.name} />
      ))}
    </>
  );
}

export function WhiteCorrection() {
  const { settings, update, app } = useStore();
  const { caseState } = useLive();
  const [calibration, setCalibration] = useState<DeviceWhite[] | null>(null);
  const previewing = useRef(settings.WhitePreview);
  previewing.current = settings.WhitePreview;

  useEffect(() => () => void (previewing.current && update({ WhitePreview: '' })), []);
  useEffect(() => void (caseState.available && host.call('white.calibration').then(setCalibration, () => setCalibration([]))), [caseState.available]);

  const keyboard = settings.KeyboardLight;
  const dimWhite: LightCorrection = keyboard.DimWhite ?? { Warmth: keyboard.Warmth, Red: keyboard.Red, Green: keyboard.Green, Blue: keyboard.Blue };
  const withDimWhite = (patch: Partial<LightCorrection>) => ({ KeyboardLight: { ...keyboard, DimWhite: { ...dimWhite, ...patch } } });

  return (
    <>
      <Note>Balances every colour against the device's corrected white, so white, cyan and pale colours look the same on every device. Pure red, green and blue stay as they are. Moving case effects use each device's closest warm/cool instead, so they stay in one strip and in step. The mic's own built-in effects run inside the mic and stay as they are.</Note>
      {caseState.available && calibration && <CaseWhite calibration={calibration} />}
      {app.keyboard && (
        <>
          <WhiteSection
            description="Red switches tint the keyboard's white warm. Make it cooler or lower the red to match the case."
            light={keyboard}
            onChange={(patch) => update({ KeyboardLight: { ...keyboard, ...patch } })}
            onPreview={(patch) => preview({ KeyboardLight: { ...keyboard, ...patch } })}
            title="Keyboard"
          >
            <ShowWhite device="Keyboard" />
          </WhiteSection>
          <WhiteSection
            description="The keyboard's white shifts as it dims. Tune it again here at half brightness. It applies at half brightness and below, and blends into the correction above as the keyboard gets brighter."
            light={dimWhite}
            onChange={(patch) => update(withDimWhite(patch))}
            onPreview={(patch) => preview(withDimWhite(patch))}
            title="Dim keyboard"
          >
            <ShowWhite description="Lights it in plain white at half brightness while you adjust. Turns off when you leave this tab." device="KeyboardDim" />
          </WhiteSection>
        </>
      )}
      {app.micLights && (
        <WhiteSection
          description="For a ring whose factory white is off. Applies to whites Stagehand draws on the mic."
          light={settings.MicLight}
          onChange={(patch) => update({ MicLight: { ...settings.MicLight, ...patch } })}
          onPreview={(patch) => preview({ MicLight: { ...settings.MicLight, ...patch } })}
          title="Mic"
        >
          <ShowWhite device="Mic" />
        </WhiteSection>
      )}
    </>
  );
}
