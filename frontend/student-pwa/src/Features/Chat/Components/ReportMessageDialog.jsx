import { useState } from "react";
import Button from "../../../Components/Button";
import Dialog from "../../../Components/Dialog";
import LoadingIndicator from "../../../Components/LoadingIndicator";
import { reportMessage } from "../chatApi";
import "./ReportMessageDialog.css";

// The API receives the reason value; students see the Arabic label.
const REPORT_REASONS = [
  {
    label: "محتوى مسيء أو غير لائق",
    value: "Inappropriate content",
  },
  {
    label: "رسائل مزعجة أو إعلانات",
    value: "Spam",
  },
  {
    label: "معلومات مضللة",
    value: "Misinformation",
  },
  {
    label: "سبب آخر",
    value: "Other",
  },
];

export default function ReportMessageDialog({ message, onClose, onReported, returnFocusRef }) {
  const [reason, setReason] = useState(REPORT_REASONS[0].value);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState("");
  const [isReported, setIsReported] = useState(false);

  async function handleReport() {
    if (isSubmitting) return;

    setIsSubmitting(true);
    setError("");

    try {
      await reportMessage(message.messageId, reason);
      onReported();
      setIsReported(true);
    } catch (err) {
      if (err.status === 409) {
        setError("سبق لك الإبلاغ عن هذه الرسالة");
      } else if (err.status === 403) {
        setError("ليس لديك صلاحية للإبلاغ عن هذه الرسالة");
      } else if (err.status === 404) {
        setError("الرسالة غير موجودة");
      } else {
        setError("تعذر إرسال البلاغ، حاول مرة أخرى");
      }
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <Dialog
      open
      onClose={onClose}
      title={isReported ? "تم إرسال البلاغ" : "الإبلاغ عن رسالة"}
      description={isReported ? (
        <span role="status">تم إرسال البلاغ بنجاح وهو بانتظار المراجعة</span>
      ) : (
        <>سيراجع مشرفو الزمرة رسالة <strong className="report-dialog-sender">{message.studentName || "الطالب"}</strong></>
      )}
      busy={isSubmitting}
      returnFocusRef={returnFocusRef}
      footer={isReported ? (
        // Mount a fresh button so focus moves to Close when the receipt appears.
        <Button key="report-receipt-close" variant="secondary" size="md" onClick={onClose} autoFocus>
          إغلاق
        </Button>
      ) : (
        <>
          <Button variant="secondary" size="md" onClick={onClose} disabled={isSubmitting}>
            إلغاء
          </Button>
          <Button variant="danger" size="md" onClick={handleReport} loading={isSubmitting}>
            <span className="zumrah-dialog-button-content">
              {isSubmitting && <LoadingIndicator inline decorative />}
              {isSubmitting ? "جارٍ الإرسال" : "إرسال البلاغ"}
            </span>
          </Button>
        </>
      )}
    >
      {!isReported && (
        <>
          <blockquote className="report-dialog-quote" dir="auto">
            {message.content}
          </blockquote>
          <fieldset className="report-dialog-reasons" disabled={isSubmitting}>
            <legend>سبب البلاغ</legend>
            {REPORT_REASONS.map((option) => (
              <label key={option.value} className="report-dialog-reason">
                <input
                  type="radio"
                  name="report-reason"
                  value={option.value}
                  checked={reason === option.value}
                  onChange={() => setReason(option.value)}
                />
                {option.label}
              </label>
            ))}
          </fieldset>
          {error && <p className="zumrah-dialog-error" role="alert">{error}</p>}
        </>
      )}
    </Dialog>
  );
}
