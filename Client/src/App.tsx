import React, { useState, useRef, useEffect } from "react";
import { Input, Button, Card, Spin, Avatar } from "antd";
import { SendOutlined, RobotOutlined, UserOutlined } from "@ant-design/icons";
import { motion } from "framer-motion";
import api from "./axios";

type Message = { role: "interviewer" | "candidate"; text: string };

function App() {
    const [messages, setMessages] = useState<Message[]>([]);
    const [input, setInput] = useState("");
    const [loading, setLoading] = useState(false);
    const [questionCount, setQuestionCount] = useState(0);
    const [interviewEnded, setInterviewEnded] = useState(false);
    const messagesEndRef = useRef<HTMLDivElement | null>(null);

    useEffect(() => {
        messagesEndRef.current?.scrollIntoView({ behavior: "smooth" });
    }, [messages]);

    const startInterview = async () => {
        setLoading(true);
        try {
            const res = await api.post(
                "/interview/start",
                { position: "C# Junior Developer" }, // ← JSON объект
                { headers: { "Content-Type": "application/json" } }
            );
            setMessages([{ role: "interviewer", text: res.data }]);
            setQuestionCount(1);
        } finally {
            setLoading(false);
        }
    };


    const sendAnswer = async () => {
        if (!input.trim() || interviewEnded) return;

        const userMsg: Message = { role: "candidate", text: input };
        setMessages((prev) => [...prev, userMsg]);
        setInput("");

        // 🔴 Проверка: если вопросов уже 10 → не ходим в API
        if (questionCount >= 10) {
            setMessages((prev) => [
                ...prev,
                { role: "interviewer", text: "Спасибо за интервью! Вопросы закончились 🎉" },
            ]);
            setInterviewEnded(true);
            return;
        }

        setLoading(true);
        try {
            const res = await api.post(
                "/interview/answer",
                { answer: userMsg.text }, // JSON объект
                { headers: { "Content-Type": "application/json" } }
            );

            setMessages((prev) => [...prev, { role: "interviewer", text: res.data }]);
            setQuestionCount((prev) => prev + 1);
        } finally {
            setLoading(false);
        }
    };

    return (
        <div className="app-container">
            <Card title="AI Интервьюер" className="chat-card">
                <div className="messages">
                    {messages.map((m, i) => (
                        <motion.div
                            key={i}
                            className={`message ${m.role}`}
                            initial={{ opacity: 0, y: 10 }}
                            animate={{ opacity: 1, y: 0 }}
                            transition={{ duration: 0.3 }}
                        >
                            {m.role === "interviewer" ? (
                                <Avatar icon={<RobotOutlined />} className="avatar" />
                            ) : (
                                <Avatar icon={<UserOutlined />} className="avatar user-avatar" />
                            )}
                            <div className="bubble">{m.text}</div>
                        </motion.div>
                    ))}

                    {loading && (
                        <div className="message interviewer">
                            <Avatar icon={<RobotOutlined />} className="avatar" />
                            <div className="bubble typing">
                                <Spin size="small" /> Интервьюер пишет...
                            </div>
                        </div>
                    )}
                    <div ref={messagesEndRef} />
                </div>

                {!interviewEnded && (
                    <div className="input-row">
                        <Input
                            value={input}
                            onChange={(e) => setInput(e.target.value)}
                            placeholder="Введите свой ответ..."
                            onPressEnter={sendAnswer}
                            disabled={loading}
                        />
                        <Button
                            type="primary"
                            onClick={sendAnswer}
                            icon={<SendOutlined />}
                            disabled={loading}
                        />
                    </div>
                )}

                {messages.length === 0 && (
                    <div className="start-button">
                        <Button type="primary" onClick={startInterview}>
                            Начать интервью
                        </Button>
                    </div>
                )}

                {interviewEnded && (
                    <div className="end-message">
                        <Button type="default" disabled>
                            Интервью завершено ✅
                        </Button>
                    </div>
                )}
            </Card>
        </div>
    );
}

export default App;
