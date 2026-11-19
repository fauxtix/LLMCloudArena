// window.copyToClipboard = async (text) => {
//     try {
//         await navigator.clipboard.writeText(text);
//         return true;
//     } catch (err) {
//         // Fallback
//         try {
//             const ta = document.createElement("textarea");
//             ta.value = text;
//             ta.style.position = "fixed";
//             ta.style.left = "-999999px";
//             ta.style.top = "-999999px";
//             document.body.appendChild(ta);
//             ta.focus();
//             ta.select();
//             document.execCommand('copy');
//             document.body.removeChild(ta);
//             return true;
//         } catch {
//             console.error("Falha ao copiar", err);
//             return false;
//         }
//     }
// };

window.copyToClipboard = async (text) => {
    try {
        await navigator.clipboard.writeText(text);
        return { ok: true, method: "navigator" };
    } catch (err) {
        const ta = document.createElement("textarea");
        ta.value = text;
        ta.style.position = "fixed";
        ta.style.opacity = "0";
        document.body.appendChild(ta);
        ta.focus();
        ta.select();

        const success = document.execCommand("copy");
        document.body.removeChild(ta);

        return { ok: success, method: "fallback" };
    }
};

// Lê o clipboard para o cockpit de avaliação. Requer contexto seguro
// (HTTPS ou localhost) e permissão do browser; devolve null quando indisponível.
window.readFromClipboard = async () => {
    try {
        if (!navigator.clipboard || !navigator.clipboard.readText) {
            return null;
        }
        return await navigator.clipboard.readText();
    } catch {
        return null;
    }
};
