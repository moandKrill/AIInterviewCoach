import React, { useState } from "react";
import { Card, Select, InputNumber, Button, Space } from "antd";

type DifficultyLevel = "Easy" | "Medium" | "Hard";

interface StartPanelProps {
    onStart: (category: string, difficulty: DifficultyLevel, count: number) => void;
}

const StartPanel: React.FC<StartPanelProps> = ({ onStart }) => {
    const [category, setCategory] = useState<string>("General");
    const [difficulty, setDifficulty] = useState<DifficultyLevel>("Easy");
    const [count, setCount] = useState<number>(5);

    const handleSubmit = () => {
        onStart(category, difficulty, count);
    };

    return (
        <Card title="Начало собеседования" style={{ maxWidth: 400, margin: "0 auto" }}>
            <Space direction="vertical" size="large" style={{ width: "100%" }}>
                <div>
                    <span>Категория: </span>
                    <Select
                        value={category}
                        onChange={setCategory}
                        style={{ width: "100%" }}
                        options={[
                            { value: "General", label: "Общие вопросы" },
                            { value: "CSharp", label: "C#" },
                            { value: "JavaScript", label: "JavaScript" }
                        ]}
                    />
                </div>

                <div>
                    <span>Сложность: </span>
                    <Select
                        value={difficulty}
                        onChange={(value) => setDifficulty(value as DifficultyLevel)}
                        style={{ width: "100%" }}
                        options={[
                            { value: "Easy", label: "Легкий" },
                            { value: "Medium", label: "Средний" },
                            { value: "Hard", label: "Сложный" }
                        ]}
                    />
                </div>

                <div>
                    <span>Количество вопросов: </span>
                    <InputNumber
                        min={1}
                        max={20}
                        value={count}
                        onChange={(val) => setCount(val || 1)}
                        style={{ width: "100%" }}
                    />
                </div>

                <Button type="primary" onClick={handleSubmit} block>
                    Начать
                </Button>
            </Space>
        </Card>
    );
};

export default StartPanel;
