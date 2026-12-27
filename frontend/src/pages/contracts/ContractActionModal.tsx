import { useState } from 'react';
import { Button, Checkbox, Input, Message, Modal } from 'rsuite';
import type { Contract } from '../../api/contractApi';
import { renewSchema, terminateSchema } from '../../schemas/contractSchema';
import { useContractStore } from '../../stores/useContractStore';

interface Props {
  mode: 'renew' | 'terminate';
  contract: Contract;
  onClose: () => void;
}

export default function ContractActionModal({ mode, contract, onClose }: Props) {
  const { renew, terminate, error: apiError } = useContractStore();
  const [newEndDate, setNewEndDate] = useState('');
  const [force, setForce] = useState(false);
  const [reason, setReason] = useState('');
  const [error, setError] = useState('');

  const submit = async () => {
    setError('');
    if (mode === 'renew') {
      const parsed = renewSchema.safeParse({ newEndDate });
      if (!parsed.success) return setError(parsed.error.issues[0].message);
      if (await renew(contract.id, parsed.data.newEndDate)) onClose();
    } else {
      const parsed = terminateSchema.safeParse({ force, reason });
      if (!parsed.success) return setError(parsed.error.issues[0].message);
      if (await terminate(contract.id, parsed.data)) onClose();
    }
  };

  return (
    <Modal open onClose={onClose} size="xs">
      <Modal.Header>
        <Modal.Title>{mode === 'renew' ? 'Gia hạn' : 'Thanh lý'}: {contract.contractCode}</Modal.Title>
      </Modal.Header>
      <Modal.Body>
        {(error || apiError) && <Message type="error">{error || apiError}</Message>}
        {mode === 'renew' ? (
          <label>Ngày kết thúc mới<Input type="date" onChange={setNewEndDate} /></label>
        ) : (
          <>
            <Checkbox checked={force} onChange={(_, checked) => setForce(checked)}>Cưỡng chế (chỉ Admin)</Checkbox>
            {force && <Input as="textarea" rows={3} placeholder="Lý do" onChange={setReason} />}
          </>
        )}
      </Modal.Body>
      <Modal.Footer>
        <Button onClick={onClose}>Hủy</Button>
        <Button appearance="primary" onClick={() => void submit()}>Xác nhận</Button>
      </Modal.Footer>
    </Modal>
  );
}
