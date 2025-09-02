import axios from "axios";

const api = axios.create({
    baseURL: "https://localhost:7179/api", // адрес твоего backend'а
    headers: {
        "Content-Type": "application/json",
    },
});

export default api;