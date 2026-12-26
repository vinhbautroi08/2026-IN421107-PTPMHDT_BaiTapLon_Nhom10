import { Button, Tag } from 'rsuite';
import type { MyGatePass } from '../../api/gatePassApi';
import { formatDate } from './format';

export function QrCard({ pass, onCopy }: { pass: MyGatePass; onCopy: () => void }) {
  return (
    <article className="pass">
      <header className="pass-head">
        <strong>{pass.fullName}</strong>
        <span>{pass.studentCode}, phòng {pass.roomNumber} ({pass.buildingName})</span>
      </header>
      <img className="pass-qr" src={`data:image/png;base64,${pass.qrImageBase64}`} alt="Mã QR ra vào cổng" />
      <footer className="pass-foot">
        <Tag color={pass.daysLeft <= 14 ? 'orange' : 'green'}>
          {pass.daysLeft > 0 ? `Còn ${pass.daysLeft} ngày` : 'Hết hạn hôm nay'}
        </Tag>
        <span>Hiệu lực đến hết ngày {formatDate(pass.contractEndDate)}</span>
        <Button appearance="link" onClick={onCopy}>Sao chép mã để quét thử</Button>
      </footer>
    </article>
  );
}
