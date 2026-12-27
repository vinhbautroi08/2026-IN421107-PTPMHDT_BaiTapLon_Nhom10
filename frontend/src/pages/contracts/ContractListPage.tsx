import { useEffect, useState } from 'react';
import { Button, ButtonGroup, Message, Pagination, Table, Tag } from 'rsuite';
import type { Contract } from '../../api/contractApi';
import { useContractStore } from '../../stores/useContractStore';
import ContractActionModal from './ContractActionModal';
import CreateContractModal from './CreateContractModal';
import TransferRoomModal from './TransferRoomModal';

const { Column, HeaderCell, Cell } = Table;
type Action = { mode: 'create' } | { mode: 'transfer' | 'renew' | 'terminate'; contract: Contract };

export default function ContractListPage() {
  const { contracts, total, filter, loading, error, loadContracts } = useContractStore();
  const [action, setAction] = useState<Action | null>(null);
  const close = () => setAction(null);

  useEffect(() => {
    void loadContracts();
  }, [loadContracts]);

  return (
    <>
      <h3>Hợp đồng nội trú</h3>
      {error && !action && <Message type="error">{error}</Message>}
      <Button appearance="primary" onClick={() => setAction({ mode: 'create' })}>Xếp phòng</Button>
      <Table autoHeight data={contracts} loading={loading} rowKey="id">
        <Column flexGrow={2}><HeaderCell>Mã HĐ</HeaderCell><Cell dataKey="contractCode" /></Column>
        <Column flexGrow={2}><HeaderCell>Sinh viên</HeaderCell><Cell dataKey="studentName" /></Column>
        <Column flexGrow={1}><HeaderCell>Phòng</HeaderCell><Cell dataKey="roomNumber" /></Column>
        <Column flexGrow={1}><HeaderCell>Kết thúc</HeaderCell><Cell dataKey="endDate" /></Column>
        <Column flexGrow={1}>
          <HeaderCell>Trạng thái</HeaderCell>
          <Cell>{(row) => <Tag color={row.status === 'Active' ? 'green' : 'red'}>{row.status}</Tag>}</Cell>
        </Column>
        <Column width={260}>
          <HeaderCell>Thao tác</HeaderCell>
          <Cell style={{ padding: 6 }}>
            {(row) => row.status === 'Active' && (
              <ButtonGroup size="sm">
                <Button onClick={() => setAction({ mode: 'transfer', contract: row as Contract })}>Chuyển</Button>
                <Button onClick={() => setAction({ mode: 'renew', contract: row as Contract })}>Gia hạn</Button>
                <Button onClick={() => setAction({ mode: 'terminate', contract: row as Contract })}>Thanh lý</Button>
              </ButtonGroup>
            )}
          </Cell>
        </Column>
      </Table>
      <Pagination
        total={total} limit={filter.pageSize ?? 10} activePage={filter.page ?? 1}
        onChangePage={(page) => void loadContracts({ page })} prev next
      />
      {action?.mode === 'create' && <CreateContractModal onClose={close} />}
      {action?.mode === 'transfer' && <TransferRoomModal contract={action.contract} onClose={close} />}
      {(action?.mode === 'renew' || action?.mode === 'terminate') && (
        <ContractActionModal mode={action.mode} contract={action.contract} onClose={close} />
      )}
    </>
  );
}
