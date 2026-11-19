window.scrollToBottom = function(element) {
    if (element) element.scrollTop = element.scrollHeight;
};
window.scrollElementToTop = function(element) {
    if (element) element.scrollTo({ top: 0, behavior: 'smooth' });
};
window.getScrollState = function(element) {
    if (!element) return { ScrollHeight: 0, ScrollTop: 0, ClientHeight: 0 };
    return { ScrollHeight: element.scrollHeight, ScrollTop: element.scrollTop, ClientHeight: element.clientHeight };
};
