window.ajudaInterop = {
    _handler: null,
    _dotNetRef: null,

    register: function (dotNetRef) {
        this.unregister();
        this._dotNetRef = dotNetRef;

        this._handler = function (e) {
            var target = e.target;
            var link = target && target.closest
                ? target.closest('a[href^="/ajuda?tab="]')
                : null;

            if (!link || !link.closest('.ajuda-markdown')) {
                return;
            }

            e.preventDefault();

            var tab = null;
            try {
                var url = new URL(link.getAttribute('href'), window.location.origin);
                tab = url.searchParams.get('tab');
            } catch (err) {
                return;
            }

            if (tab && window.ajudaInterop._dotNetRef) {
                window.ajudaInterop._dotNetRef.invokeMethodAsync('SelectTabFromJs', tab);
            }
        };

        document.addEventListener('click', this._handler, true);
    },

    unregister: function () {
        if (this._handler) {
            document.removeEventListener('click', this._handler, true);
        }
        this._handler = null;
        this._dotNetRef = null;
    }
};
