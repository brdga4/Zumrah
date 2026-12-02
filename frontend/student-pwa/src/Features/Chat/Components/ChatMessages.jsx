import { useState, useEffect, useRef, useLayoutEffect } from "react";
import { Send } from "lucide-react";
import { getChatHistory } from "../chatApi";
import LoadingIndicator from "../../../Components/LoadingIndicator";

import "./ChatMessages.css";

import ChatMessageBubble from "./ChatMessageBubble";

import { createChatConnection } from "../chatConnection";

const MAX_MESSAGE_LENGTH = 2000;

// Fetch and display messages for the selected chat room
export default function ChatMessages({ roomId, studentId }) {
  // State to store the chat messages
  const [messages, setMessages] = useState([]);
  
  // Store the cursor for the next page of older messages.
  const [nextBefore, setNextBefore] = useState(null);
  // Track whether older messages are being loaded.
  const [isLoadingOlder, setIsLoadingOlder] = useState(false);
  // Prevent multiple pagination requests at the same time.
  const loadingOlderRef = useRef(false);


  const [loadedRoomId, setLoadedRoomId] = useState(null);
  // Returning to a room starts a fresh history request, even if it was loaded before.
  if (loadedRoomId !== null && loadedRoomId !== roomId) {
    setLoadedRoomId(null);
  }
  const loading = Boolean(roomId) && loadedRoomId !== roomId;

  // Track removed IDs for this room visit so delayed messages cannot bring them back.
  const removedMessageIdsRef = useRef(new Set());
  const initialLiveMessagesRef = useRef(null);

  // Reference to the SignalR connection
  const connectionRef = useRef(null);
  // Reference to the messages list container for scrolling
  const messagesListRef = useRef(null);
  // Remember the scroll position before loading older messages.
  const scrollRestoreRef = useRef(null);
  // Keep track of the active older-messages request.
const olderRequestRef = useRef(null);
  // State for the message input
  const [messageText, setMessageText] = useState("");
  const [isSending, setIsSending] = useState(false);
  const pendingSendRef = useRef(null);

  //------------------------------------------------------------------------------------------------------------------------------------------------------ 
  useEffect(() => {
    if (!roomId) return;

    const controller = new AbortController();
    const removedIds = new Set();
    removedMessageIdsRef.current = removedIds;
    const liveMessages = [];
    initialLiveMessagesRef.current = liveMessages;

    async function loadInitialHistory() {
      let history = [];
      let before = null;

      try {
        const data = await getChatHistory(roomId, { signal: controller.signal });
        history = data.messages ?? [];
        before = data.nextBefore ?? null;
      } catch (error) {
        if (!controller.signal.aborted) {
          console.error("Failed to load chat history:", error);
        }
      }

      // A request from a previous room visit must never update the current conversation.
      if (controller.signal.aborted) return;

      // History may have been read before a removal. Keep live arrivals without duplicates.
      const messagesById = new Map();
      for (const message of [...history, ...liveMessages]) {
        const id = String(message.messageId).toLowerCase();
        if (!removedIds.has(id) && !messagesById.has(id)) {
          messagesById.set(id, message);
        }
      }
      initialLiveMessagesRef.current = null;
      setMessages([...messagesById.values()]);
      setNextBefore(before);
      setLoadedRoomId(roomId);
    }

    loadInitialHistory();

    return () => {
      controller.abort();
      // Cancel older history requests when switching rooms.
      olderRequestRef.current?.abort();

      // Clear the saved scroll position.
      scrollRestoreRef.current = null;
    };
  }, [roomId]);

  // Load older messages when the student scrolls to the top.
  async function loadOlderMessages() {
    if (!roomId || loadedRoomId !== roomId || !nextBefore || loadingOlderRef.current) return;

    loadingOlderRef.current = true;
    setIsLoadingOlder(true);

    const controller = new AbortController();
    const removedIds = removedMessageIdsRef.current;
    olderRequestRef.current = controller;
    try {
      // Fetch the previous page using the pagination cursor.
      const data = await getChatHistory(roomId, {
        before: nextBefore,
        signal: controller.signal,
      });

      // Ignore results from a cancelled request.
      if (controller.signal.aborted) return;

      // Save the current scroll position before adding older messages.
      const list = messagesListRef.current;

      if (list) {
        scrollRestoreRef.current = {
          scrollHeight: list.scrollHeight,
          scrollTop: list.scrollTop,
        };
      }

      // Older pages can also contain messages removed while the request was pending.
      setMessages((previous) => {
        const existingIds = new Set(
          previous.map((message) => String(message.messageId).toLowerCase())
        );

        const olderMessages = (data.messages ?? []).filter((message) => {
          const id = String(message.messageId).toLowerCase();
          return !removedIds.has(id) && !existingIds.has(id);
        });

        return [...olderMessages, ...previous];
      });

      // Store the cursor for the next page.
      setNextBefore(data.nextBefore ?? null);

    } catch (error) {
      if (error.name !== "AbortError") {
        console.error("Failed to load older messages:", error);
      }
    } finally {
      if (olderRequestRef.current === controller) {
        olderRequestRef.current = null;
        loadingOlderRef.current = false;
        setIsLoadingOlder(false);
      }
    }
  }
  //--------------------------------------------------------------------------------------------------------------------------
  // Connect to SignalR and receive new messages
useEffect(() => {
  if (!roomId) return;

  const connection = createChatConnection();
  const activeRoomId = String(roomId).toLowerCase();
  const removedIds = removedMessageIdsRef.current;
  let cancelled = false;

  // Apply admin removals to the open conversation as soon as the hub delivers them.
  function handleMessageRemoved({ messageId, chatRoomId }) {
    if (cancelled || !messageId || String(chatRoomId).toLowerCase() !== activeRoomId) return;

    const id = String(messageId).toLowerCase();
    if (removedIds.has(id)) return;

    removedIds.add(id);
    setMessages((previous) => {
      const remaining = previous.filter((message) => String(message.messageId).toLowerCase() !== id);
      return remaining.length === previous.length ? previous : remaining;
    });
  }

  connection.on("MessageRemoved", handleMessageRemoved);

  function handleMessageRejected() {
    const pendingSend = pendingSendRef.current;
    if (!cancelled && pendingSend?.connection === connection) {
      pendingSend.rejected = true;
    }
  }

  connection.on("MessageRejected", handleMessageRejected);

  // Receive new messages from the backend
  function handleReceiveMessage(message) {
    if (cancelled || String(message.chatRoomId).toLowerCase() !== activeRoomId) return;

    const id = String(message.messageId).toLowerCase();
    if (removedIds.has(id)) return;

    // Buffer arrivals until the initial history is ready to merge them.
    if (initialLiveMessagesRef.current) {
      initialLiveMessagesRef.current.push(message);
      return;
    }

    setMessages((previous) => {
      if (previous.some((m) => String(m.messageId).toLowerCase() === id)) {
        return previous;
      }
      return [...previous, message];
    });
  }

  connection.on("ReceiveMessage", handleReceiveMessage);

  // Rejoin the room after reconnecting
  connection.onreconnected(() => {
    if (!cancelled) {
      connection.invoke("JoinRoom", roomId).catch(console.error);
    }
  });

  async function connect() {
    try {
      await connection.start();

      if (cancelled) {
        await connection.stop();
        return;
      }

      await connection.invoke("JoinRoom", roomId);
      if (cancelled) return;
      connectionRef.current = connection;
      console.log("SignalR joined room:", roomId);
    } catch (error) {
      if (!cancelled) console.error("SignalR connection failed:", error);
    }
  }

  connect();

  // Disconnect when leaving the room
  return () => {
    cancelled = true;
    if (connectionRef.current === connection) {
      connectionRef.current = null;
      pendingSendRef.current = null;
      setIsSending(false);
    }
    connection.off("MessageRemoved", handleMessageRemoved);
    connection.off("MessageRejected", handleMessageRejected);
    connection.off("ReceiveMessage", handleReceiveMessage);
    connection.stop();
  };
}, [roomId]);


  // Restore the scroll position after older messages are added.
  useLayoutEffect(() => {
    const list = messagesListRef.current;
    if (!list) return;

    const savedPosition = scrollRestoreRef.current;

    if (savedPosition) {
      // Keep the student at the same message after loading older history.
      list.scrollTop =
        savedPosition.scrollTop +
        (list.scrollHeight - savedPosition.scrollHeight);

      scrollRestoreRef.current = null;
      return;
    }

    // Scroll to the latest message when no restoration is needed.
    list.scrollTop = list.scrollHeight;
  }, [messages, loading]);
  //--------------------------------------------------------------------------------------------------------------------------------
  if (!roomId) return null;
  if (loading) return <LoadingIndicator label="جارٍ تحميل الرسائل" />;
  //--------------------------------------------------------------------------------------------------------------------------------

  const content = messageText.trim();
  const canSend = content.length > 0 && content.length <= MAX_MESSAGE_LENGTH;

  async function handleSendMessage() {
    if (!canSend || pendingSendRef.current) return;

    const connection = connectionRef.current;
    if (!connection) return;

    // The rejection event has no request ID, so only one send can be pending.
    const pendingSend = { connection, rejected: false, draftChanged: false };
    pendingSendRef.current = pendingSend;
    setIsSending(true);

    try {
      await connection.invoke("SendMessage", roomId, content);
      if (pendingSendRef.current !== pendingSend) return;

      // The hub sends MessageRejected to this connection before completing a rejected send.
      if (!pendingSend.rejected && !pendingSend.draftChanged) {
        setMessageText("");
      }
    } catch (error) {
      if (pendingSendRef.current !== pendingSend) return;
      console.error("Failed to send message:", error);
    } finally {
      if (pendingSendRef.current === pendingSend) {
        pendingSendRef.current = null;
        setIsSending(false);
      }
    }
  }

  //--------------------------------------------------------------------------------------------------------------------------------
  return (
    <div className="chat-messages">
      <div
        className="chat-messages-list"
        ref={messagesListRef}
        onScroll={(event) => {
          // Load older messages when scrolling near the top.
          if (event.currentTarget.scrollTop <= 60) {
            loadOlderMessages();
          }
        }}
      >
        {isLoadingOlder && (
          <LoadingIndicator label="جارٍ تحميل الرسائل السابقة" />
        )}
        {messages.map((message) => (
          <ChatMessageBubble
            key={message.messageId}
            message={message}
            isOutgoing={String(message.studentId) === String(studentId)}
          />
        ))}
      </div>
      <div className="chat-composer">
        <input
          type="text"
          placeholder="اكتب رسالتك..."
          aria-label="نص الرسالة"
          maxLength={MAX_MESSAGE_LENGTH}
          value={messageText}
          onChange={(event) => {
            const pendingSend = pendingSendRef.current;
            if (pendingSend) pendingSend.draftChanged = true;
            setMessageText(event.target.value);
          }}
          onKeyDown={(event) => {
            if (event.key === "Enter") {
              event.preventDefault();
              handleSendMessage();
            }
          }}
        />
        <button
          type="button"
          onClick={handleSendMessage}
          disabled={!canSend || isSending}
          aria-label="إرسال الرسالة"
        >
          <Send size={22} aria-hidden="true" />
        </button>
      </div>
    </div>
  );
}
