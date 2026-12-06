import { useEffect, useRef, useState } from "react";
import { Ellipsis, Flag } from "lucide-react";
import ReportMessageDialog from "./ReportMessageDialog";
import "./ChatMessageBubble.css";

export default function ChatMessageBubble({ message, isOutgoing }) {
  const [isMenuOpen, setIsMenuOpen] = useState(false);
  const [isReportDialogOpen, setIsReportDialogOpen] = useState(false);
  const [isReported, setIsReported] = useState(false);
  const menuRef = useRef(null);
  // The menu closes on open, so restore focus to its persistent trigger.
  const optionsButtonRef = useRef(null);

  // Only allow reporting other students' messages with a valid message ID
  const canReport = !isOutgoing && Boolean(message.messageId);

  // Close the three-dot menu when clicking outside of it
  useEffect(() => {
    if (!isMenuOpen) return;

    function handleOutsideClick(event) {
      if (!menuRef.current?.contains(event.target)) {
        setIsMenuOpen(false);
      }
    }

    document.addEventListener("pointerdown", handleOutsideClick);

    return () => {
      document.removeEventListener("pointerdown", handleOutsideClick);
    };
  }, [isMenuOpen]);

  return (
    <>
      <div className={`chat-message ${isOutgoing ? "outgoing" : "incoming"}`}>
        <div className="chat-bubble">
          {!isOutgoing && (
            <div className="chat-bubble-header">
              <span className="chat-sender">{message.studentName}</span>
              {canReport && (
                <div className="chat-message-actions" ref={menuRef}>
                  <button
                    ref={optionsButtonRef}
                    type="button"
                    className="chat-message-options-button"
                    aria-label="خيارات الرسالة"
                    aria-expanded={isMenuOpen}
                    onClick={() => setIsMenuOpen(!isMenuOpen)}
                  >
                    <Ellipsis size={18} aria-hidden="true" />
                  </button>

                  {isMenuOpen && (
                    <div className="chat-message-menu">
                      <button
                        type="button"
                        className="chat-message-report-option"
                        disabled={isReported}
                        onClick={() => {
                          setIsMenuOpen(false);
                          setIsReportDialogOpen(true);
                        }}
                      >
                        <Flag size={18} strokeWidth={1.8} aria-hidden="true" />
                        {isReported ? "تم الإبلاغ عن الرسالة" : "الإبلاغ عن الرسالة"}
                      </button>
                    </div>
                  )}
                </div>
              )}
            </div>
          )}

          <p className="chat-text" dir="auto">{message.content}</p>

          {message.sentAt && (
            <time className="chat-time" dateTime={message.sentAt}>
              {new Date(message.sentAt).toLocaleTimeString("en-US", {
                timeZone: "Asia/Riyadh",
                hour: "2-digit",
                minute: "2-digit",
              })}
            </time>
          )}
        </div>
      </div>

      {isReportDialogOpen && (
        <ReportMessageDialog
          message={message}
          returnFocusRef={optionsButtonRef}
          onClose={() => setIsReportDialogOpen(false)}
          onReported={() => setIsReported(true)}
        />
      )}
    </>
  );
}
