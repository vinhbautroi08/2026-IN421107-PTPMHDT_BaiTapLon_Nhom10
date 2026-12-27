import { useEffect, useState } from 'react';
import { Button, Message, Modal, SelectPicker } from 'rsuite';
import type { Contract } from '../../api/contractApi';
import { transferSchema } from '../../schemas/contractSchema';
import { useContractStore } from '../../stores/useContractStore';
import { useRoomStore } from '../../stores/useRoomStore';

export default function TransferRoomModal({ contract, onClose }: { contract: Contract; onClose: () => void }) {
  const transfer = useContractStore((s) => s.transfer);
  const apiError = useContractStore((s) => s.error);
  const { rooms, loadRooms } = useRoomStore();
  const [targetRoomId, setTargetRoomId] = useState('');
  const [error, setError] = useState('');

  useEffect(() => {
    void loadRooms({ page: 1, pageSize: 100 });
  }, [loadRooms]);

  const submit = async () => {
    const parsed = transferSchema.safeParse({ targetRoomId });
    if (!parsed.success) return setError(parsed.error.issues[0].message);
    setError('');
    if (await transfer(contract.id, parsed.data.targetRoomId)) onClose();
  };

  return (
    <Modal open onClose={onClose} size="xs">
      <Modal.Header><Modal.Title>Chuyển phòng: {contract.studentName}</Modal.Title></Modal.Header>
      <Modal.Body>
        {(error || apiError) && <Message type="error">{error || apiError}</Message>}
        <p>Phòng hiện tại: {contract.roomNumber}</p>
        <SelectPicker block placeholder="Phòng mới"
          data={rooms.filter((r) => r.id !== contract.roomId)
            .map((r) => ({ label: `${r.buildingName} - ${r.roomNumber}`, value: r.id }))}
          onChange={(v) => setTargetRoomId(v ?? '')} />
      </Modal.Body>
      <Modal.Footer>
        <Button onClick={onClose}>Hủy</Button>
        <Button appearance="primary" onClick={() => void submit()}>Chuyển</Button>
      </Modal.Footer>
    </Modal>
  );
}
