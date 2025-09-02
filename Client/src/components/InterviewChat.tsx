import React, { useState, useEffect, useRef } from "react";
import { Input, Button, Typography, Avatar } from "antd";
import { UserOutlined, RobotOutlined } from "@ant-design/icons";
import api from "../axios"; 

interface Message {
  role: "ai" | "user";
  text: string;
}

interface InterviewChatProps {
  sessionId: string;
  firstQuestion: string;
  totalCount: number;
  onFinish: () => void;
}

const InterviewChat: React.FC<InterviewChatProps> = ({ sessionId, firstQuestion, totalCount, onFinish }) => {
  const [messages, setMessages] = useState<Message[]>([
    { role: "ai", text: firstQuestion }
  ]);
  const [input, setInput] = useState("");
  const [completed, setCompleted] = useState(false);
  const [answered, setAnswered] = useState(0);

  const messagesEndRef = useRef<HTMLDivElement | null>(null);

  // Автопрокрутка вниз при каждом новом сообщении
  useEffect(() => {
    if (messagesEndRef.current) {
      messagesEndRef.current.scrollIntoView({ behavior: "smooth" });
    }
  }, [messages]);

  const sendAnswer = async () => {
    if (!input.trim()) return;

    const userAnswer = input.trim();
    setMessages(prev => [...prev, { role: "user", text: userAnswer }]);
    setInput("");

    try {
        const res = await api.post(`/session/${sessionId}/answer`, {
            answer: userAnswer,
        });

      if (res.data.feedback) {
        setMessages(prev => [...prev, { role: "ai", text: "Feedback: " + res.data.feedback }]);
      }

      if (res.data.completed) {
        setMessages(prev => [...prev, { role: "ai", text: "Интервью завершено ✅" }]);
        if (res.data.finalFeedback) {
          setMessages(prev => [...prev, { role: "ai", text: "Итог: " + res.data.finalFeedback }]);
        }
        setCompleted(true);
        onFinish();
      } else {
        if (res.data.nextQuestion) {
          setMessages(prev => [...prev, { role: "ai", text: res.data.nextQuestion }]);
        }
        setAnswered(prev => prev + 1);
      }
    } catch (err) {
      setMessages(prev => [...prev, { role: "ai", text: "Ошибка соединения с сервером ❌" }]);
    }
  };

  return (
    <div style={{
      height: "80vh",
      display: "flex",
      flexDirection: "column",
      background: "#f5f5f5",
      borderRadius: 12,
      boxShadow: "0 2px 8px rgba(0,0,0,0.1)",
      padding: 16
    }}>
      {/* Заголовок с прогрессом */}
      <Typography.Text style={{ marginBottom: 8, fontWeight: 500 }}>
        Вопрос {answered + 1} из {totalCount}
      </Typography.Text>

      {/* Сообщения */}
      <div style={{ flex: 1, overflowY: "auto", marginBottom: 8 }}>
        {messages.map((m, i) => (
          <div
            key={i}
            style={{
              display: "flex",
              alignItems: "flex-start",
              justifyContent: m.role === "user" ? "flex-end" : "flex-start",
              margin: "10px 0"
            }}
          >
            {/* Аватар слева для AI */}
            {m.role === "ai" && (
              <Avatar
                style={{ marginRight: 8, backgroundColor: "#1890ff" }}
                icon={<RobotOutlined />}
              />
            )}

            {/* Сообщение */}
            <div
              style={{
                maxWidth: "70%",
                padding: "10px 14px",
                borderRadius: 16,
                background: m.role === "user" ? "#1890ff" : "#e6e6e6",
                color: m.role === "user" ? "white" : "black",
                wordWrap: "break-word"
              }}
            >
              {m.text}
            </div>

            {/* Аватар справа для User */}
            {m.role === "user" && (
              <Avatar
                style={{ marginLeft: 8, backgroundColor: "#87d068" }}
                icon={<UserOutlined />}
              />
            )}
          </div>
        ))}
        {/* "якорь" для прокрутки вниз */}
        <div ref={messagesEndRef} />
      </div>

      {/* Поле ввода */}
      {!completed && (
        <div style={{ display: "flex" }}>
          <Input
            value={input}
            onChange={e => setInput(e.target.value)}
            onPressEnter={sendAnswer}
            placeholder="Введите ваш ответ..."
          />
          <Button type="primary" onClick={sendAnswer} style={{ marginLeft: 8 }}>
            Отправить
          </Button>
        </div>
      )}
    </div>
  );
};

export default InterviewChat;
