import { useEffect, useRef, useState } from 'react';
import { Button, Input, Notification, Radio, RadioGroup, useToaster, type InputProps } from 'rsuite';
import type { Direction } from '../../api/gatePassApi';
import { formatDateTime } from '../../components/common/format';
import { gateScanSchema } from '../../schemas/gateScanSchema';
import { useGateStore } from '../../stores/useGateStore';

export default function GuardScannerPage() {
  const { outcome, loading, scan, reset } = useGateStore();
  const [token, setToken] = useState('');
  const [direction, setDirection] = useState<Direction>('In');
  const [invalid, setInvalid] = useState<string | null>(null);
  const input = useRef<HTMLInputElement>(null);
  const toaster = useToaster();

  useEffect(() => { reset(); input.current?.focus(); }, [reset]);

  // Máy quét QR USB gõ mã như bàn phím rồi nhấn Enter
  const submit = async () => {
    if (loading) return;
    const parsed = gateScanSchema.safeParse({ token, direction });
    if (!parsed.success) {
      setInvalid(parsed.error.issues[0].message);
      return;
    }
    setInvalid(null);
    const result = await scan(parsed.data);
    setToken('');
    input.current?.focus();
    if (result.kind === 'ok' && result.result.isLateCurfew) {
      toaster.push(
        <Notification type="warning" header="Về trễ giờ giới nghiêm" closable>
          {result.result.fullName}, phòng {result.result.roomNumber}
        </Notification>,
        { placement: 'topEnd', duration: 6000 },
      );
    }
  };

  const tone = !outcome ? 'idle' : outcome.kind === 'rejected' ? 'deny' : outcome.result.isLateCurfew ? 'late' : 'pass';

  return (
    <>
      <h2>Quét mã tại cổng</h2>
      <div className="scan-form">
        <RadioGroup inline appearance="picker" value={direction} onChange={(v) => setDirection(v as Direction)}>
          <Radio value="In">Đi vào</Radio>
          <Radio value="Out">Đi ra</Radio>
        </RadioGroup>
        <Input
          inputRef={input} size="lg" value={token} placeholder="Quét hoặc dán mã QR, rồi nhấn Enter"
          onChange={((v: string) => { setToken(v); setInvalid(null); }) as InputProps['onChange']}
          onPressEnter={() => void submit()}
        />
        {invalid && <p className="field-error" role="alert">{invalid}</p>}
        <Button appearance="primary" size="lg" loading={loading} onClick={() => void submit()}>Kiểm tra mã</Button>
      </div>

      <div className={`gate gate-${tone}`} role="status">
        {!outcome && <p>Chưa có lượt quét.</p>}
        {outcome?.kind === 'rejected' && (<><h3>Không cho qua</h3><p>{outcome.message}</p></>)}
        {outcome?.kind === 'ok' && (
          <>
            <h3>{outcome.result.isLateCurfew ? 'Cho vào, ghi nhận về trễ' : outcome.result.direction === 'In' ? 'Cho vào' : 'Cho ra'}</h3>
            <p className="gate-name">{outcome.result.fullName}</p>
            <p>{outcome.result.studentCode}, phòng {outcome.result.roomNumber} ({outcome.result.buildingName})</p>
            <p>{formatDateTime(outcome.result.scannedAt)}</p>
          </>
        )}
      </div>
    </>
  );
}
