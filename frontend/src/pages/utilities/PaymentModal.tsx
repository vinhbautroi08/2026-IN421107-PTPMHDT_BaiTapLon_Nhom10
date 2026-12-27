import { useState } from 'react';
import { Button, Input, Message, Modal, SelectPicker } from 'rsuite';
import type { UtilityBill } from '../../api/utilityApi';
import { paymentSchema } from '../../schemas/utilitySchema';
import { useUtilityStore } from '../../stores/useUtilityStore';

export default function PaymentModal({ bill, onClose }: { bill: UtilityBill; onClose: () => void }) {
  const { pay, loading, error } = useUtilityStore();
  const [studentId, setStudentId] = useState('');
  const [amount, setAmount] = useState('');
  const [method, setMethod] = useState('Cash');
  const [transactionCode, setTransactionCode] = useState('');
  const [invalid, setInvalid] = useState<string | null>(null);

  const students = bill.shares
    .filter((s) => s.balance > 0)
    .map((s) => ({ value: s.studentId, label: `${s.studentId.slice(0, 8)} - còn ${s.balance.toLocaleString('vi-VN')} đ` }));

  const submit = async () => {
    const parsed = paymentSchema.safeParse({ studentId, amount, method, transactionCode });
    if (!parsed.success) {
      setInvalid(parsed.error.issues[0].message);
      return;
    }
    setInvalid(null);
    if (await pay(bill.id, parsed.data)) onClose();
  };

  return (
    <Modal open onClose={onClose}>
      <Modal.Header><Modal.Title>Thanh toán kỳ {bill.billingMonth}</Modal.Title></Modal.Header>
      <Modal.Body>
        {(invalid ?? error) && <Message type="error" showIcon>{invalid ?? error}</Message>}
        <p>Sinh viên</p>
        <SelectPicker block data={students} value={studentId} onChange={(v) => setStudentId(v ?? '')} />
        <p>Số tiền (đ)</p>
        <Input value={amount} onChange={setAmount} />
        <p>Hình thức</p>
        <SelectPicker block searchable={false} cleanable={false} value={method} onChange={(v) => setMethod(v ?? 'Cash')}
          data={[{ value: 'Cash', label: 'Tiền mặt' }, { value: 'BankTransfer', label: 'Chuyển khoản' }]} />
        {method === 'BankTransfer' && (
          <>
            <p>Mã giao dịch</p>
            <Input value={transactionCode} onChange={setTransactionCode} />
          </>
        )}
      </Modal.Body>
      <Modal.Footer>
        <Button onClick={onClose}>Hủy</Button>
        <Button appearance="primary" loading={loading} onClick={() => void submit()}>Xác nhận</Button>
      </Modal.Footer>
    </Modal>
  );
}
