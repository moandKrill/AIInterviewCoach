export interface SessionData {
    category: string;
    difficulty: "Easy" | "Medium" | "Hard";
    count: number;
}

export interface Question {
    id: number;
    text: string;
    userAnswer?: string;
    aiFeedback?: string;
}

export interface ResultData {
    sessionId: string;
    questions: Question[];
    overallScore: number;
}