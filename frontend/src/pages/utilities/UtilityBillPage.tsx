import { useEffect, useState } from 'react';
import { Button, Input, Message, Table } from 'rsuite';
import { utilityApi, type UtilityBill } from '../../api/utilityApi';
import { useUtilityStore } from '../../stores/useUtilityStore';
import PaymentModal from './PaymentModal';

const { Column, HeaderCell, Cell } = Table;

async function downloadReceipt(billId: string) {
  const url = URL.createObjectURL(await utilityApi.getReceipt(billId));
  const link = document.createElement('a');
  link.href = url;
  link.download = `receipt-${billId}.pdf`;
  link.click();
  URL.revokeObjectURL(url);
}

export default function UtilityBillPage() {
  const { bills, loading, error, loadBills, generateBill } = useUtilityStore();
  const [roomId, setRoomId] = useState('');
  const [month, setMonth] = useState('');
  const [selected, setSelected] = useState<UtilityBill | null>(null);
  const [downloadError, setDownloadError] = useState<string | null>(null);

  useEffect(() => { void loadBills(); }, [loadBills]);

  const download = (id: string) => {
    setDownloadError(null);
    downloadReceipt(id).catch(() => setDownloadError('Không tải được biên lai.'));
  };

  return (
    <>
      <h2>Hóa đơn điện nước</h2>
      {(error ?? downloadError) && <Message type="error" showIcon>{error ?? downloadError}</Message>}
      <Input placeholder="Mã phòng (ID)" value={roomId} onChange={setRoomId} />
      <Input placeholder="Kỳ (yyyy-MM)" value={month} onChange={setMonth} />
      <Button appearance="primary" loading={loading} disabled={!roomId || !month}
        onClick={() => void generateBill(roomId, month)} style={{ margin: '12px 0' }}>
        Tạo hóa đơn
      </Button>
      <Table data={bills} autoHeight loading={loading}>
        <Column flexGrow={1}><HeaderCell>Kỳ</HeaderCell><Cell dataKey="billingMonth" /></Column>
        <Column flexGrow={1}><HeaderCell>Tổng tiền</HeaderCell>
          <Cell>{(row) => `${(row as UtilityBill).totalAmount.toLocaleString('vi-VN')} đ`}</Cell>
        </Column>
        <Column flexGrow={1}><HeaderCell>Đã thu</HeaderCell>
          <Cell>{(row) => `${(row as UtilityBill).paidAmount.toLocaleString('vi-VN')} đ`}</Cell>
        </Column>
        <Column flexGrow={1}><HeaderCell>Trạng thái</HeaderCell><Cell dataKey="status" /></Column>
        <Column width={220}><HeaderCell>Thao tác</HeaderCell>
          <Cell>
            {(row) => {
              const bill = row as UtilityBill;
              return bill.status === 'Paid'
                ? <Button size="xs" onClick={() => download(bill.id)}>Tải biên lai</Button>
                : <Button size="xs" onClick={() => setSelected(bill)}>Thanh toán</Button>;
            }}
          </Cell>
        </Column>
      </Table>
      {selected && <PaymentModal bill={selected} onClose={() => setSelected(null)} />}
    </>
  );
}
