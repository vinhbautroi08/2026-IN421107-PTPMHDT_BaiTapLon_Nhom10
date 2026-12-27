import { useState } from 'react';
import { Container, Content, Nav } from 'rsuite';
import ContractListPage from './pages/contracts/ContractListPage';
import RoomListPage from './pages/rooms/RoomListPage';

export default function App() {
  const [page, setPage] = useState('rooms');

  return (
    <Container style={{ padding: 24 }}>
      <Nav appearance="tabs" activeKey={page} onSelect={(key) => setPage(String(key))}>
        <Nav.Item eventKey="rooms">Phòng</Nav.Item>
        <Nav.Item eventKey="contracts">Hợp đồng</Nav.Item>
      </Nav>
      <Content>{page === 'rooms' ? <RoomListPage /> : <ContractListPage />}</Content>
    </Container>
  );
}
