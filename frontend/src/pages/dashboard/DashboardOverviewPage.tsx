import { useEffect } from 'react';
import { Button, Loader, Message, Progress, Table } from 'rsuite';
import { GateLogTable } from '../../components/common/GateLogTable';
import { formatDateTime, formatMoney } from '../../components/common/format';
import { useGateStore } from '../../stores/useGateStore';

const { Column, HeaderCell, Cell } = Table;

export default function DashboardOverviewPage() {
  const { dashboard: d, error, loadDashboard } = useGateStore();

  useEffect(() => { void loadDashboard(); }, [loadDashboard]);

  if (!d) {
    return error
      ? <Message type="error" showIcon>{error} <Button appearance="link" onClick={() => void loadDashboard()}>Thử lại</Button></Message>
      : <Loader content="Đang tải số liệu..." />;
  }

  const maxMonth = Math.max(1, ...d.months.map((m) => m.collected + m.outstanding));
  const kpis = [
    ['Tỷ lệ lấp đầy', `${d.occupancyRate}%`, `${d.totalOccupied}/${d.totalCapacity} chỗ`],
    ['Đã thu (6 tháng)', formatMoney(d.totalCollected), 'tiền điện nước'],
    ['Còn nợ (6 tháng)', formatMoney(d.totalOutstanding), 'tiền điện nước'],
    ['Lượt về trễ', String(d.lateEntries30Days), 'trong 30 ngày'],
  ];

  return (
    <>
      <h2>Tổng quan ký túc xá</h2>
      <dl className="kpis">
        {kpis.map(([label, value, note]) => (
          <div key={label}><dt>{label}</dt><dd>{value}</dd><small>{note}</small></div>
        ))}
      </dl>

      <section className="block">
        <h3>Lấp đầy theo tòa</h3>
        {d.buildings.map((b) => (
          <div key={b.buildingName} className="row">
            <span>{b.buildingName} ({b.occupied}/{b.capacity})</span>
            <Progress.Line percent={b.rate} />
          </div>
        ))}
      </section>

      <section className="block">
        <h3>Thu và công nợ theo tháng</h3>
        {d.months.length === 0 && <p>Chưa có hóa đơn nào.</p>}
        {d.months.map((m) => (
          <div key={m.month} className="row">
            <span>{m.month}</span>
            <div>
              <div className="bar" aria-hidden="true">
                <i className="bar-paid" style={{ width: `${(m.collected / maxMonth) * 100}%` }} />
                <i className="bar-debt" style={{ width: `${(m.outstanding / maxMonth) * 100}%` }} />
              </div>
              <small>Đã thu {formatMoney(m.collected)}, còn nợ {formatMoney(m.outstanding)}</small>
            </div>
          </div>
        ))}
      </section>

      <section className="block">
        <h3>Sinh viên về trễ nhiều nhất</h3>
        <Table data={d.topViolators} autoHeight>
          <Column width={100}><HeaderCell>Mã SV</HeaderCell><Cell dataKey="studentCode" /></Column>
          <Column flexGrow={1}><HeaderCell>Họ tên</HeaderCell><Cell dataKey="fullName" /></Column>
          <Column width={80}><HeaderCell>Số lần</HeaderCell><Cell dataKey="count" /></Column>
          <Column width={180}><HeaderCell>Lần gần nhất</HeaderCell><Cell>{(r) => formatDateTime(r.lastAt)}</Cell></Column>
        </Table>
      </section>

      <GateLogTable />
    </>
  );
}
