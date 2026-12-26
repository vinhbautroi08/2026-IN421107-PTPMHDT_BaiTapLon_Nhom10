import { useEffect, useState } from 'react';
import { Checkbox, Message, Pagination, Table, Tag } from 'rsuite';
import { useGateStore } from '../../stores/useGateStore';
import { formatDateTime } from './format';

const { Column, HeaderCell, Cell } = Table;

export function GateLogTable() {
  const { logs, logTotal, loading, error, loadLogs } = useGateStore();
  const [page, setPage] = useState(1);
  const [lateOnly, setLateOnly] = useState(false);

  useEffect(() => { void loadLogs(page, lateOnly); }, [page, lateOnly, loadLogs]);

  return (
    <section className="block">
      <h3>Nhật ký ra vào</h3>
      {error && <Message type="error">{error}</Message>}
      <Checkbox checked={lateOnly} onChange={(_, checked) => { setLateOnly(checked); setPage(1); }}>
        Chỉ lượt về trễ
      </Checkbox>
      <Table data={logs} loading={loading} autoHeight>
        <Column width={180}><HeaderCell>Thời điểm</HeaderCell><Cell>{(r) => formatDateTime(r.scannedAt)}</Cell></Column>
        <Column width={100}><HeaderCell>Mã SV</HeaderCell><Cell dataKey="studentCode" /></Column>
        <Column flexGrow={1} minWidth={160}><HeaderCell>Họ tên</HeaderCell><Cell dataKey="fullName" /></Column>
        <Column width={90}><HeaderCell>Phòng</HeaderCell><Cell dataKey="roomNumber" /></Column>
        <Column width={80}><HeaderCell>Hướng</HeaderCell><Cell>{(r) => (r.direction === 'In' ? 'Vào' : 'Ra')}</Cell></Column>
        <Column width={110}><HeaderCell>Giới nghiêm</HeaderCell>
          <Cell>{(r) => (r.isLateCurfew ? <Tag color="orange">Về trễ</Tag> : null)}</Cell>
        </Column>
      </Table>
      <Pagination total={logTotal} limit={10} activePage={page} onChangePage={setPage} prev next />
    </section>
  );
}
