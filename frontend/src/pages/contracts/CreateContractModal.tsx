import { useEffect, useState } from 'react';
import { Button, Input, Message, Modal, SelectPicker } from 'rsuite';
import { studentApi, type Student } from '../../api/studentApi';
import { contractSchema } from '../../schemas/contractSchema';
import { useContractStore } from '../../stores/useContractStore';
import { useRoomStore } from '../../stores/useRoomStore';

export default function CreateContractModal({ onClose }: { onClose: () => void }) {
  const createContract = useContractStore((s) => s.createContract);
  const apiError = useContractStore((s) => s.error);
  const { rooms, loadRooms } = useRoomStore();
  const [students, setStudents] = useState<Student[]>([]);
  const [form, setForm] = useState({ studentId: '', roomId: '', startDate: '', endDate: '', depositAmount: '0' });
  const [error, setError] = useState('');
  const set = (key: keyof typeof form, value: string) => setForm((f) => ({ ...f, [key]: value }));

  useEffect(() => {
    void loadRooms({ page: 1, pageSize: 100 });
    studentApi.search('').then(setStudents).catch(() => setError('Không tải được danh sách sinh viên.'));
  }, [loadRooms]);

  const submit = async () => {
    const parsed = contractSchema.safeParse(form);
    if (!parsed.success) return setError(parsed.error.issues[0].message);
    setError('');
    if (await createContract(parsed.data)) onClose();
  };

  return (
    <Modal open onClose={onClose} size="xs">
      <Modal.Header><Modal.Title>Xếp phòng</Modal.Title></Modal.Header>
      <Modal.Body style={{ display: 'grid', gap: 10 }}>
        {(error || apiError) && <Message type="error">{error || apiError}</Message>}
        <SelectPicker block placeholder="Sinh viên"
          data={students.map((s) => ({ label: `${s.studentCode} - ${s.fullName}`, value: s.id }))}
          onChange={(v) => set('studentId', v ?? '')} />
        <SelectPicker block placeholder="Phòng"
          data={rooms.map((r) => ({ label: `${r.buildingName} - ${r.roomNumber}`, value: r.id }))}
          onChange={(v) => set('roomId', v ?? '')} />
        <label>Ngày bắt đầu<Input type="date" onChange={(v) => set('startDate', v)} /></label>
        <label>Ngày kết thúc<Input type="date" onChange={(v) => set('endDate', v)} /></label>
        <label>Tiền cọc<Input type="number" value={form.depositAmount} onChange={(v) => set('depositAmount', v)} /></label>
      </Modal.Body>
      <Modal.Footer>
        <Button onClick={onClose}>Hủy</Button>
        <Button appearance="primary" onClick={() => void submit()}>Lưu</Button>
      </Modal.Footer>
    </Modal>
  );
}
