import { useCallback, useEffect, useRef, useState } from 'react';
import { host, type DiagnosticCheck, type DiagnosticsReport } from '../../../shared/bridge/bridge.ts';
import { Badge, Banner, Button, Note, Row, Section } from '../../../shared/components/ui/index.ts';

const uptime = (seconds: number) => {
  const days = Math.floor(seconds / 86400);
  const hours = Math.floor((seconds % 86400) / 3600);
  const minutes = Math.floor((seconds % 3600) / 60);
  return [days && `${days} d`, (days || hours) && `${hours} h`, `${minutes} min`].filter(Boolean).join(' ');
};

const summary = (report: DiagnosticsReport) =>
  [
    `Stagehand ${report.version}`,
    `Agent: ${report.agent.running ? `running ${uptime(report.agent.uptimeSeconds ?? 0)}, version ${report.agent.version ?? 'unknown'}` : 'not running'}`,
    ...report.checks.map((check) => `${check.label}: ${check.ok ? 'OK' : 'Problem'} (${check.detail})`),
    '',
    'Recent errors:',
    ...(report.errors.length > 0 ? report.errors : ['none']),
    '',
    'Log tail:',
    ...report.log,
  ].join('\n');

function Chip({ check, index }: { check: DiagnosticCheck; index: number }) {
  return (
    <div className="status-chip animate-pop" data-ok={check.ok} style={{ animationDelay: `${index * 60}ms`, animationFillMode: 'backwards' }}>
      <span className="status-dot" />
      <span className="grid min-w-0">
        <span className="text-body">{check.label}</span>
        <span className="truncate text-small text-muted" title={check.detail}>
          {check.detail}
        </span>
      </span>
    </div>
  );
}

export function DiagnosticsPanel() {
  const [report, setReport] = useState<DiagnosticsReport | null>(null);
  const [error, setError] = useState('');
  const [copied, setCopied] = useState(false);
  const logEnd = useRef<HTMLPreElement>(null);

  const load = useCallback(
    () =>
      host.call('diagnostics.get').then(
        (next) => {
          setReport(next);
          setError('');
        },
        (failure: Error) => setError(failure.message),
      ),
    [],
  );

  useEffect(() => {
    void load();
    const timer = setInterval(() => void load(), 10000);
    return () => clearInterval(timer);
  }, [load]);

  useEffect(() => {
    if (logEnd.current) logEnd.current.scrollTop = logEnd.current.scrollHeight;
  }, [report?.log.length]);

  const copy = async () => {
    if (!report) return;
    try {
      await navigator.clipboard.writeText(summary(report));
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    } catch (failure) {
      setError((failure as Error).message);
    }
  };

  return (
    <>
      <Section
        title="Diagnostics"
        description="What Stagehand can reach right now. Refreshes every few seconds."
        action={
          <div className="flex flex-wrap gap-2">
            <Button icon="repeat" onClick={() => void load()} size="small" variant="text">
              Refresh
            </Button>
            <Button icon="panel" onClick={() => host.call('diagnostics.openLogFolder')} size="small" variant="text">
              Open log folder
            </Button>
            <Button disabled={!report} icon={copied ? 'check' : 'copy'} onClick={copy} size="small" variant="secondary">
              {copied ? 'Copied' : 'Copy diagnostics'}
            </Button>
          </div>
        }
      >
        {error && (
          <Banner
            action={
              <Button onClick={() => void load()} size="small" variant="secondary">
                Try again
              </Button>
            }
            tone="danger"
          >
            {error}
          </Banner>
        )}
        <div aria-busy={!report && !error} className="panel-row grid grid-cols-[repeat(auto-fit,minmax(11rem,1fr))] gap-3">
          {report
            ? report.checks.map((check, index) => <Chip check={check} index={index} key={check.id} />)
            : !error && [0, 1, 2, 3].map((slot) => <div className="status-chip h-14 animate-pulse" key={slot} />)}
        </div>
        {report && (
          <>
            <Row hint={report.agent.running ? `Up for ${uptime(report.agent.uptimeSeconds ?? 0)}` : 'Lights, lyrics and automations are paused until it starts.'} label="Background agent">
              <Badge tone={report.agent.running ? 'live' : 'wip'}>{report.agent.running ? 'Running' : 'Not running'}</Badge>
            </Row>
            <Row hint={report.agent.version && report.agent.version !== report.version ? `The agent runs ${report.agent.version}. Restart Stagehand to update it.` : undefined} label="Version">
              {report.version}
            </Row>
          </>
        )}
      </Section>
      {report && (
        <>
          <Section title="Recent errors">
            {report.errors.length === 0 ? (
              <Note>No errors in the recent log.</Note>
            ) : (
              <ul className="panel-row grid max-h-48 select-text gap-1 overflow-auto font-mono text-micro text-danger">
                {report.errors.map((line, index) => (
                  <li className="break-words" key={index}>
                    {line}
                  </li>
                ))}
              </ul>
            )}
          </Section>
          <Section title="Log">
            <pre className="panel-row m-0 max-h-72 select-text overflow-auto whitespace-pre-wrap break-words font-mono text-micro text-muted" ref={logEnd}>
              {report.log.length > 0 ? report.log.join('\n') : 'The log is empty.'}
            </pre>
          </Section>
        </>
      )}
    </>
  );
}
