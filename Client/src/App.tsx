import React, { useState, useRef, useEffect } from "react";
import { Input, Button, Card, Spin, Avatar, message as antdMessage } from "antd";
import { SendOutlined, RobotOutlined, UserOutlined } from "@ant-design/icons";
import { motion } from "framer-motion";
import api from "./axios";

type Message = { role: "interviewer" | "candidate"; text: string };

function App() {
    const [messages, setMessages] = useState<Message[]>([]);
    const [input, setInput] = useState("");
    const [loading, setLoading] = useState(false);
    const [interviewEnded, setInterviewEnded] = useState(false);
    const messagesEndRef = useRef<HTMLDivElement | null>(null);

    useEffect(() => {
        messagesEndRef.current?.scrollIntoView({ behavior: "smooth" });
    }, [messages]);

    const appendMessage = (m: Message) =>
        setMessages((prev) => [...prev, m]);

    const startInterview = async () => {
        if (loading || messages.length > 0) return;
        setLoading(true);
        try {
            const res = await api.post(
                "/interview/start",
                { position: "C# Junior Developer" },
                { headers: { "Content-Type": "application/json" } }
            );

            const text: string = res.data?.message ?? String(res.data ?? "");
            const completed: boolean = Boolean(res.data?.completed);

            setMessages([{ role: "interviewer", text }]);
            setInterviewEnded(completed);
        } catch (err: any) {
            console.error(err);
            antdMessage.error(err?.response?.data ?? "Не удалось начать интервью");
        } finally {
            setLoading(false);
        }
    };

    const sendAnswer = async () => {
        if (!input.trim() || interviewEnded || loading) return;

        const userText = input.trim();
        setInput("");
        appendMessage({ role: "candidate", text: userText });

        setLoading(true);
        try {
            const res = await api.post(
                "/interview/answer",
                { answer: userText },
                { headers: { "Content-Type": "application/json" } }
            );

            const text: string = res.data?.message ?? String(res.data ?? "");
            const completed: boolean = Boolean(res.data?.completed);

            appendMessage({ role: "interviewer", text });
            if (completed) setInterviewEnded(true);
        } catch (err: any) {
            console.error(err);
            antdMessage.error(err?.response?.data ?? "Ошибка при отправке ответа");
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
                        <Button type="primary" onClick={startInterview} disabled={loading}>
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
