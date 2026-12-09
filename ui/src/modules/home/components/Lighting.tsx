import { Row, Select } from '../../../shared/components/ui/index.ts';
import { useState } from 'react';
import { host } from '../../../shared/bridge/bridge.ts';
import { useLive } from '../../../shared/store/store.tsx';

export function ProfilePicker() {
  const { lighting, setLighting } = useLive();
  const [error, setError] = useState('');
  if (!lighting || lighting.profiles.length === 0) return null;
  const apply = async (id: string) => {
    setError('');
    try {
      setLighting(await host.call('lighting.profile.apply', { id }));
    } catch (failure) {
      setError((failure as Error).message);
    }
  };
  return (
    <Row hint={error && <span className="text-danger">{error}</span>} label="Lighting profile">
      <Select size="small"
        aria-label="Lighting profile"
        disabled={!lighting.available}
        onChange={apply}
        options={lighting.profiles.map((profile) => ({ value: profile.Id, label: profile.Name }))}
        placeholder="No profile"
        value={lighting.activeProfile}
      />
    </Row>
  );
}