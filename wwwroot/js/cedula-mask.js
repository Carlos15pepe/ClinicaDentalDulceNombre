/*
    MÁSCARA DE CÉDULA FÍSICA COSTARRICENSE
    Aplica el formato X-XXXX-XXXX mientras se escribe en cualquier
    <input data-cedula-mask>. Acepta solo dígitos, quita ceros iniciales
    (forma antigua 01-0234-0567) y limita a 9 dígitos.
    El servidor vuelve a normalizar y validar el valor.
*/
(function () {
    'use strict';

    function soloDigitos(valor) {
        return valor.replace(/\D/g, '').replace(/^0+/, '').slice(0, 9);
    }

    function formatear(digitos) {
        if (digitos.length <= 1) return digitos;
        if (digitos.length <= 5) return digitos[0] + '-' + digitos.slice(1);
        return digitos[0] + '-' + digitos.slice(1, 5) + '-' + digitos.slice(5);
    }

    // Posición del cursor en el texto formateado después de N dígitos
    function posicionTrasDigitos(texto, cantidad) {
        if (cantidad === 0) return 0;
        var vistos = 0;
        for (var i = 0; i < texto.length; i++) {
            if (/\d/.test(texto[i]) && ++vistos === cantidad) return i + 1;
        }
        return texto.length;
    }

    function aplicar(input) {
        var cursor = input.selectionStart == null ? input.value.length : input.selectionStart;
        var digitosAntesCursor = soloDigitos(input.value.slice(0, cursor)).length;
        var nuevo = formatear(soloDigitos(input.value));

        if (nuevo !== input.value) {
            input.value = nuevo;
            if (document.activeElement === input) {
                var pos = posicionTrasDigitos(nuevo, digitosAntesCursor);
                input.setSelectionRange(pos, pos);
            }
        }
    }

    function inicializar() {
        var campos = document.querySelectorAll('input[data-cedula-mask]');
        for (var i = 0; i < campos.length; i++) {
            var campo = campos[i];
            campo.addEventListener('input', function () { aplicar(this); });
            aplicar(campo); // formatea el valor inicial (ej. al editar: 102340567 -> 1-0234-0567)
        }
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', inicializar);
    } else {
        inicializar();
    }
})();
