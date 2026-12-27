import { useEffect, useState } from 'react';
import { Button, Input, Message, Table } from 'rsuite';
import { meterReadingSchema } from '../../schemas/utilitySchema';
import { useUtilityStore } from '../../stores/useUtilityStore';

const { Column, HeaderCell, Cell } = Table;

const fields = [
  ['roomId', 'Mã phòng (ID)'],
  ['billingMonth', 'Kỳ (yyyy-MM)'],
  ['electricNewIndex', 'Chỉ số điện mới'],
  ['waterNewIndex', 'Chỉ số nước mới'],
  ['electricOldIndex', 'Chỉ số điện cũ (chỉ lần đầu)'],
  ['waterOldIndex', 'Chỉ số nước cũ (chỉ lần đầu)'],
] as const;

export default function MeterReadingPage() {
  const { readings, loading, error, loadReadings, recordReading } = useUtilityStore();
  const [form, setForm] = useState<Record<string, string>>({});
  const [invalid, setInvalid] = useState<string | null>(null);

  useEffect(() => { void loadReadings(); }, [loadReadings]);

  const submit = async () => {
    const required = ['electricNewIndex', 'waterNewIndex'].every((k) => form[k]?.trim());
    const parsed = meterReadingSchema.safeParse(form);
    if (!required || !parsed.success) {
      setInvalid(!required ? 'Nhập chỉ số điện và nước mới' : parsed.error!.issues[0].message);
      return;
    }
    setInvalid(null);
    if (await recordReading(parsed.data)) setForm({});
  };

  return (
    <>
      <h2>Ghi chỉ số điện nước</h2>
      {(invalid ?? error) && <Message type="error" showIcon>{invalid ?? error}</Message>}
      {fields.map(([key, label]) => (
        <label key={key} style={{ display: 'block', marginTop: 8 }}>
          {label}
          <Input value={form[key] ?? ''} onChange={(value) => setForm((f) => ({ ...f, [key]: value }))} />
        </label>
      ))}
      <Button appearance="primary" loading={loading} onClick={() => void submit()} style={{ margin: '12px 0' }}>
        Lưu chỉ số
      </Button>
      <Table data={readings} autoHeight loading={loading}>
        <Column flexGrow={2}><HeaderCell>Phòng</HeaderCell><Cell dataKey="roomId" /></Column>
        <Column flexGrow={1}><HeaderCell>Kỳ</HeaderCell><Cell dataKey="billingMonth" /></Column>
        <Column flexGrow={1}><HeaderCell>Điện (kWh)</HeaderCell><Cell dataKey="electricUsage" /></Column>
        <Column flexGrow={1}><HeaderCell>Nước (m³)</HeaderCell><Cell dataKey="waterUsage" /></Column>
      </Table>
    </>
  );
}
