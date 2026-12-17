import { useEffect, useState } from 'react';

const readParams = () => new URLSearchParams(location.hash.split('?')[1] ?? '');

export function useHashParams() {
  const [params, setParams] = useState(readParams);
  useEffect(() => {
    const follow = () => setParams(readParams());
    window.addEventListener('hashchange', follow);
    return () => window.removeEventListener('hashchange', follow);
  }, []);
  return params;
}

export function useHashTab<T extends string>(tabs: readonly T[]) {
  const wanted = useHashParams().get('tab');
  const choose = (next: T) => {
    location.hash = `${location.hash.split('?')[0]}?tab=${next}`;
  };
  return [tabs.find((tab) => tab === wanted) ?? tabs[0], choose] as const;
}
