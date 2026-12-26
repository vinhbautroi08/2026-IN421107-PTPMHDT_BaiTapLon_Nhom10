import { useEffect } from 'react';
import { Button, Loader, Message, useToaster } from 'rsuite';
import { GateLogTable } from '../../components/common/GateLogTable';
import { QrCard } from '../../components/common/QrCard';
import { useGateStore } from '../../stores/useGateStore';

export default function MyQrPassPage() {
  const { myPass, error, loading, loadMyPass } = useGateStore();
  const toaster = useToaster();

  useEffect(() => { void loadMyPass(); }, [loadMyPass]);

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(myPass!.token);
      toaster.push(<Message type="success" showIcon>Đã sao chép mã.</Message>, { duration: 2000 });
    } catch {
      toaster.push(<Message type="warning" showIcon>Trình duyệt không cho sao chép.</Message>, { duration: 3000 });
    }
  };

  return (
    <>
      <h2>Thẻ ra vào cổng</h2>
      {loading && !myPass && <Loader content="Đang tải thẻ..." />}
      {!myPass && error && (
        <Message type="warning" showIcon>{error} <Button appearance="link" onClick={() => void loadMyPass()}>Thử lại</Button></Message>
      )}
      {myPass && <QrCard pass={myPass} onCopy={() => void copy()} />}
      <GateLogTable />
    </>
  );
}
