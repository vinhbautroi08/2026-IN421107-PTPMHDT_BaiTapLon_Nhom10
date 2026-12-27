import { useEffect } from 'react';
import { Message, Pagination, SelectPicker, Table, Tag } from 'rsuite';
import type { Gender } from '../../api/roomApi';
import { useRoomStore } from '../../stores/useRoomStore';

const { Column, HeaderCell, Cell } = Table;
const genders = [{ label: 'Nam', value: 'Male' }, { label: 'Nữ', value: 'Female' }];

export default function RoomListPage() {
  const { buildings, rooms, total, filter, loading, error, loadBuildings, loadRooms } = useRoomStore();

  useEffect(() => {
    void loadBuildings();
    void loadRooms();
  }, [loadBuildings, loadRooms]);

  return (
    <>
      <h3>Phòng còn trống</h3>
      {error && <Message type="error">{error}</Message>}
      <div style={{ display: 'flex', gap: 12, margin: '12px 0' }}>
        <SelectPicker
          placeholder="Tòa nhà" searchable={false} style={{ width: 200 }}
          data={buildings.map((b) => ({ label: b.name, value: b.id }))}
          value={filter.buildingId ?? null}
          onChange={(v) => void loadRooms({ buildingId: v ?? undefined, page: 1 })}
        />
        <SelectPicker
          placeholder="Giới tính" searchable={false} style={{ width: 140 }} data={genders}
          value={filter.gender ?? null}
          onChange={(v) => void loadRooms({ gender: (v ?? undefined) as Gender | undefined, page: 1 })}
        />
      </div>
      <Table autoHeight data={rooms} loading={loading} rowKey="id">
        <Column flexGrow={1}><HeaderCell>Tòa</HeaderCell><Cell dataKey="buildingName" /></Column>
        <Column flexGrow={1}><HeaderCell>Phòng</HeaderCell><Cell dataKey="roomNumber" /></Column>
        <Column flexGrow={1}>
          <HeaderCell>Sĩ số</HeaderCell>
          <Cell>{(row) => `${row.currentOccupancy}/${row.maxCapacity}`}</Cell>
        </Column>
        <Column flexGrow={1}>
          <HeaderCell>Giá / tháng</HeaderCell>
          <Cell>{(row) => `${row.monthlyRentFee.toLocaleString('vi-VN')} đ`}</Cell>
        </Column>
        <Column flexGrow={1}>
          <HeaderCell>Trạng thái</HeaderCell>
          <Cell>{(row) => <Tag color="green">{row.status}</Tag>}</Cell>
        </Column>
      </Table>
      <Pagination
        total={total} limit={filter.pageSize ?? 10} activePage={filter.page ?? 1}
        onChangePage={(page) => void loadRooms({ page })} prev next
      />
    </>
  );
}
