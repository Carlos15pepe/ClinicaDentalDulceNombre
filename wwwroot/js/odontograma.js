/*
    EDITOR DEL ODONTOGRAMA (Views/OdontogramaADO/Editar.cshtml)
    Sin librerías. Dos partes:
      1. crearModelo: estado y reglas, sin DOM. Se prueba con Node
         (ClinicaDentalDulceNombre.Tests/js/odontograma.test.js).
      2. iniciarEditor: conecta el modelo con el SVG que dibuja el servidor (_Odontograma.cshtml),
         la barra de herramientas, la tabla de hallazgos y el campo oculto MarcasJson.
    Las reglas son las mismas que OdontogramaHelper.Validar y sp_guardar_odontograma; el servidor
    vuelve a validar todo al guardar, así que esto solo ayuda al doctor a no equivocarse.
    Marca: { diente: 16, cara: "O" | null, estado: "CARIES", situacion: "P" | "T", nota: string | null }
*/
(function (global) {
    'use strict';

    var ORDEN_CARAS = 'OMDVL';
    var AUSENTE = 'AUSENTE';

    // ---------------------------------------------------------------- modelo (sin DOM)

    function crearModelo(catalogo, marcasIniciales, denticionInicial) {
        var estados = {};
        catalogo.estados.forEach(function (e) { estados[e.codigo] = e; });

        var marcas = [];
        var denticion = denticionInicial || 'P';

        function clave(m) { return m.diente + '|' + (m.cara || '') + '|' + m.estado; }

        function normalizar(m) {
            return {
                diente: Number(m.diente),
                cara: m.cara ? String(m.cara) : null,
                estado: String(m.estado),
                situacion: String(m.situacion),
                nota: m.nota ? String(m.nota) : null
            };
        }

        function denticionDe(diente) {
            var d = catalogo.dientes[String(diente)];
            return d ? d.denticion : null;
        }

        function perteneceADenticion(diente, den) {
            var propia = denticionDe(diente);
            return propia !== null && (den === 'M' || propia === den);
        }

        function buscar(diente, cara, estado) {
            var k = clave({ diente: diente, cara: cara, estado: estado });
            for (var i = 0; i < marcas.length; i++) if (clave(marcas[i]) === k) return i;
            return -1;
        }

        function estaAusente(diente) { return buscar(diente, null, AUSENTE) >= 0; }

        function delDiente(diente) { return marcas.filter(function (m) { return m.diente === diente; }); }

        function ordenEstado(codigo) { return estados[codigo] ? estados[codigo].orden : 999; }

        function nombreEstado(codigo) { return estados[codigo] ? estados[codigo].nombre : codigo; }

        function nombreCara(diente, cara) {
            var d = catalogo.dientes[String(diente)];
            return d && d.caras[cara] ? d.caras[cara] : cara;
        }

        function situacionEfectiva(codigo, elegida) {
            var e = estados[codigo];
            return e && e.fija ? e.fija : elegida;
        }

        // Ordena como la tabla del servidor: diente, diente completo primero, caras O M D V L, estado
        function ordenar(lista) {
            return lista.slice().sort(function (a, b) {
                if (a.diente !== b.diente) return a.diente - b.diente;
                var ca = a.cara === null ? -1 : ORDEN_CARAS.indexOf(a.cara);
                var cb = b.cara === null ? -1 : ORDEN_CARAS.indexOf(b.cara);
                if (ca !== cb) return ca - cb;
                return ordenEstado(a.estado) - ordenEstado(b.estado);
            });
        }

        // Si la cara tiene varias marcas se pinta la que está por tratar (igual que OdontogramaDibujo)
        function principal(lista) {
            return ordenar(lista).sort(function (a, b) {
                return (a.situacion === 'P' ? 0 : 1) - (b.situacion === 'P' ? 0 : 1);
            })[0] || null;
        }

        function describir(m) {
            var texto = nombreEstado(m.estado) + ' (' + (catalogo.situaciones[m.situacion] || m.situacion) + ')';
            return m.nota ? texto + ': ' + m.nota : texto;
        }

        function tituloCara(diente, cara) {
            var lista = ordenar(marcas.filter(function (m) { return m.diente === diente && m.cara === cara; }));
            var nombre = diente + ' · ' + nombreCara(diente, cara);
            return lista.length === 0 ? nombre + ': sin hallazgos' : nombre + ': ' + lista.map(describir).join('; ');
        }

        function tituloDiente(diente) {
            var lista = ordenar(delDiente(diente));
            return lista.length === 0 ? 'Diente ' + diente : 'Diente ' + diente + ': ' + lista.map(describir).join('; ');
        }

        /*
            aplicar: clic sobre una cara con una herramienta.
              herramienta: código de estado o 'BORRAR'
              situacionElegida: 'P' o 'T' (se ignora si el estado tiene situación fija)
              confirmado: true cuando el usuario ya aceptó la pregunta de 'confirmar'
            Devuelve { resultado, mensaje }:
              'agregada' | 'quitada' | 'cambiada' | 'sin-cambio' | 'rechazada' | 'confirmar'
        */
        function aplicar(diente, cara, herramienta, situacionElegida, confirmado) {
            diente = Number(diente);
            if (!perteneceADenticion(diente, denticion))
                return { resultado: 'rechazada', mensaje: 'El diente ' + diente + ' no pertenece a la dentición seleccionada.' };

            if (herramienta === 'BORRAR') {
                // Primero las marcas de la cara; si no tiene, las del diente completo
                var deCara = marcas.filter(function (m) { return m.diente === diente && m.cara === cara; });
                var objetivo = deCara.length > 0 ? deCara
                    : marcas.filter(function (m) { return m.diente === diente && m.cara === null; });
                if (objetivo.length === 0) return { resultado: 'sin-cambio', mensaje: 'No hay hallazgos que borrar en el diente ' + diente + '.' };
                marcas = marcas.filter(function (m) { return objetivo.indexOf(m) < 0; });
                return { resultado: 'quitada', mensaje: 'Se borraron ' + objetivo.length + ' hallazgo(s) del diente ' + diente + '.' };
            }

            var estado = estados[herramienta];
            if (!estado) return { resultado: 'rechazada', mensaje: 'Seleccione un hallazgo en la barra de herramientas.' };

            var caraMarca = estado.ambito === 'C' ? cara : null;
            if (estado.ambito === 'C' && (!cara || ORDEN_CARAS.indexOf(cara) < 0))
                return { resultado: 'rechazada', mensaje: estado.nombre + ' se registra por cara.' };

            var situacion = situacionEfectiva(herramienta, situacionElegida);
            var i = buscar(diente, caraMarca, herramienta);

            if (i >= 0) {
                if (marcas[i].situacion === situacion) {
                    marcas.splice(i, 1);
                    return { resultado: 'quitada', mensaje: 'Se quitó ' + estado.nombre.toLowerCase() + ' del diente ' + diente + '.' };
                }
                marcas[i].situacion = situacion;
                return { resultado: 'cambiada', mensaje: estado.nombre + ' del diente ' + diente + ': ' + catalogo.situaciones[situacion] + '.' };
            }

            if (herramienta !== AUSENTE && estaAusente(diente))
                return { resultado: 'rechazada', mensaje: 'El diente ' + diente + ' está marcado como ausente y no puede tener otras marcas.' };

            if (herramienta === AUSENTE) {
                var otras = delDiente(diente);
                if (otras.length > 0 && !confirmado)
                    return { resultado: 'confirmar', mensaje: 'Al marcar el diente ' + diente + ' como ausente se quitarán sus otros ' + otras.length + ' hallazgo(s). ¿Continuar?' };
                marcas = marcas.filter(function (m) { return m.diente !== diente; });
            }

            marcas.push({ diente: diente, cara: caraMarca, estado: herramienta, situacion: situacion, nota: null });
            return { resultado: 'agregada', mensaje: estado.nombre + ' en el diente ' + diente + (caraMarca ? ', cara ' + nombreCara(diente, caraMarca) : '') + '.' };
        }

        // Cambia la dentición; si hay marcas en dientes que quedan fuera, pide confirmación y las quita
        function cambiarDenticion(nueva, confirmado) {
            var fuera = marcas.filter(function (m) { return !perteneceADenticion(m.diente, nueva); });
            if (fuera.length > 0 && !confirmado)
                return { resultado: 'confirmar', mensaje: 'Se quitarán ' + fuera.length + ' hallazgo(s) de dientes que no pertenecen a la nueva dentición. ¿Continuar?' };
            marcas = marcas.filter(function (m) { return perteneceADenticion(m.diente, nueva); });
            denticion = nueva;
            return { resultado: 'cambiada', mensaje: '' };
        }

        function quitar(k) { marcas = marcas.filter(function (m) { return clave(m) !== k; }); }

        // Alterna por tratar / tratado (solo si el estado no tiene situación fija)
        function alternarSituacion(k) {
            marcas.forEach(function (m) {
                if (clave(m) === k && !(estados[m.estado] && estados[m.estado].fija))
                    m.situacion = m.situacion === 'P' ? 'T' : 'P';
            });
        }

        function cambiarNota(k, nota) {
            var texto = (nota || '').slice(0, catalogo.largoMaximoNota);
            marcas.forEach(function (m) { if (clave(m) === k) m.nota = texto.trim() === '' ? null : texto; });
        }

        // Lo que se envía en MarcasJson (mismo formato que OdontogramaMarca en C#)
        function serializar() {
            return JSON.stringify(ordenar(marcas).map(function (m) {
                return { diente: m.diente, cara: m.cara, estado: m.estado, situacion: m.situacion, nota: m.nota ? m.nota.trim() : null };
            }));
        }

        (marcasIniciales || []).forEach(function (m) { marcas.push(normalizar(m)); });

        return {
            clave: clave,
            aplicar: aplicar,
            cambiarDenticion: cambiarDenticion,
            quitar: quitar,
            alternarSituacion: alternarSituacion,
            cambiarNota: cambiarNota,
            serializar: serializar,
            marcas: function () { return ordenar(marcas); },
            denticion: function () { return denticion; },
            estaAusente: estaAusente,
            marcasDeCara: function (diente, cara) { return marcas.filter(function (m) { return m.diente === diente && m.cara === cara; }); },
            marcasDelDiente: function (diente) { return marcas.filter(function (m) { return m.diente === diente && m.cara === null; }); },
            tieneMarcas: function (diente) { return delDiente(diente).length > 0; },
            principal: principal,
            tituloCara: tituloCara,
            tituloDiente: tituloDiente,
            nombreEstado: nombreEstado,
            nombreCara: nombreCara,
            situacionFija: function (codigo) { return estados[codigo] ? estados[codigo].fija : null; },
            letra: function (codigo) { return estados[codigo] ? estados[codigo].letra : null; }
        };
    }

    // ---------------------------------------------------------------- vista (DOM)

    var SVG = 'http://www.w3.org/2000/svg';
    var CENTROS = { arriba: [20, 7], abajo: [20, 35], izquierda: [6, 21], derecha: [34, 21], centro: [20, 21] };

    function el(nombre, atributos, padre) {
        var nodo = document.createElementNS(SVG, nombre);
        Object.keys(atributos).forEach(function (a) { nodo.setAttribute(a, atributos[a]); });
        if (padre) padre.appendChild(nodo);
        return nodo;
    }

    function clase(situacion) { return situacion === 'P' ? 'por-tratar' : 'tratado'; }

    // Mismos símbolos que _Odontograma.cshtml
    function dibujarSimbolo(g, m) {
        var c = 'odo-simbolo odo-dinamico ' + clase(m.situacion);
        switch (m.estado) {
            case 'AUSENTE':
                el('line', { 'class': c, 'data-estado': m.estado, x1: -3, y1: 20, x2: 43, y2: 20 }, g); break;
            case 'EXTRACCION_INDICADA':
                var x = el('g', { 'class': c, 'data-estado': m.estado }, g);
                el('line', { x1: -2, y1: -2, x2: 42, y2: 42 }, x);
                el('line', { x1: 42, y1: -2, x2: -2, y2: 42 }, x);
                break;
            case 'CORONA':
                el('circle', { 'class': c, 'data-estado': m.estado, cx: 20, cy: 20, r: 23 }, g); break;
            case 'ENDODONCIA':
                el('line', { 'class': c, 'data-estado': m.estado, x1: 20, y1: -4, x2: 20, y2: 44 }, g); break;
            case 'IMPLANTE':
                el('rect', { 'class': c + ' odo-implante', 'data-estado': m.estado, x: -3, y: -3, width: 46, height: 46 }, g); break;
        }
    }

    function ponerTitulo(nodo, texto) {
        var t = nodo.querySelector(':scope > title');
        if (!t) t = el('title', {}, nodo);
        t.textContent = texto;
    }

    function iniciarEditor(raiz) {
        var catalogo = JSON.parse(raiz.querySelector('[data-odontograma-catalogo]').textContent);
        var campoMarcas = raiz.querySelector('input[name="MarcasJson"]');
        var formulario = raiz.closest('form') || raiz.querySelector('form');
        var aviso = raiz.querySelector('[data-odontograma-aviso]');
        var cuerpoTabla = raiz.querySelector('[data-odontograma-tabla]');
        var contador = raiz.querySelector('[data-odontograma-contador]');
        var radiosDenticion = raiz.querySelectorAll('input[name="Denticion"]');
        var radiosHerramienta = raiz.querySelectorAll('input[name="herramienta"]');
        var radiosSituacion = raiz.querySelectorAll('input[name="situacion"]');
        var observaciones = raiz.querySelector('textarea[name="Observaciones"]');

        var iniciales = [];
        try { iniciales = JSON.parse(campoMarcas.value || '[]'); } catch (e) { iniciales = []; }
        var denticionInicial = (raiz.querySelector('input[name="Denticion"]:checked') || {}).value || 'P';
        var modelo = crearModelo(catalogo, iniciales, denticionInicial);
        var sucio = false;

        function avisar(texto) { if (aviso) aviso.textContent = texto || ''; }
        function valor(radios) { for (var i = 0; i < radios.length; i++) if (radios[i].checked) return radios[i].value; return null; }
        function marcarSucio() { sucio = true; campoMarcas.value = modelo.serializar(); }

        function mostrarDenticion() {
            raiz.querySelectorAll('[data-vista-denticion]').forEach(function (v) {
                v.hidden = v.getAttribute('data-vista-denticion') !== modelo.denticion();
            });
        }

        function pintarDiente(numero) {
            raiz.querySelectorAll('g.odo-diente[data-diente="' + numero + '"]').forEach(function (g) {
                g.querySelectorAll('.odo-dinamico, .odo-letra').forEach(function (n) { n.remove(); });
                g.querySelectorAll('.odo-simbolo').forEach(function (n) { n.remove(); });

                g.querySelectorAll('polygon[data-cara]').forEach(function (p) {
                    var cara = p.getAttribute('data-cara');
                    var principal = modelo.principal(modelo.marcasDeCara(numero, cara));
                    p.setAttribute('class', 'odo-cara' + (principal ? ' ' + clase(principal.situacion) : ''));
                    ponerTitulo(p, modelo.tituloCara(numero, cara));
                    p.setAttribute('aria-label', modelo.tituloCara(numero, cara));
                    if (principal) {
                        var centro = CENTROS[p.getAttribute('data-posicion')] || CENTROS.centro;
                        var t = el('text', { 'class': 'odo-letra', x: centro[0], y: centro[1], 'aria-hidden': 'true' }, g);
                        t.textContent = modelo.letra(principal.estado) || '?';
                    }
                });

                modelo.marcasDelDiente(numero).forEach(function (m) { dibujarSimbolo(g, m); });
                g.classList.toggle('ausente', modelo.estaAusente(numero));
                g.classList.toggle('con-hallazgos', modelo.tieneMarcas(numero));
                ponerTitulo(g, modelo.tituloDiente(numero));
            });
        }

        function pintarTodo() {
            Object.keys(catalogo.dientes).forEach(function (n) { pintarDiente(Number(n)); });
            pintarTabla();
        }

        function celda(fila, texto) { var td = document.createElement('td'); td.textContent = texto; fila.appendChild(td); return td; }

        function pintarTabla() {
            var lista = modelo.marcas();
            cuerpoTabla.textContent = '';
            if (contador) contador.textContent = String(lista.length);
            if (lista.length === 0) {
                var vacia = document.createElement('tr');
                var td = celda(vacia, 'Sin hallazgos. Elija un hallazgo en la barra y haga clic en una cara o en un diente.');
                td.colSpan = 6; td.className = 'text-muted';
                cuerpoTabla.appendChild(vacia);
                return;
            }
            lista.forEach(function (m) {
                var k = modelo.clave(m);
                var fila = document.createElement('tr');
                celda(fila, String(m.diente));
                celda(fila, m.cara ? modelo.nombreCara(m.diente, m.cara) : 'Diente completo');
                celda(fila, modelo.nombreEstado(m.estado));

                var tdSit = document.createElement('td');
                var fija = modelo.situacionFija(m.estado);
                if (fija) {
                    // Situación fija: etiqueta, no botón
                    var etiqueta = document.createElement('span');
                    etiqueta.className = 'badge ' + (m.situacion === 'P' ? 'bg-danger' : 'bg-primary');
                    etiqueta.textContent = catalogo.situaciones[m.situacion];
                    etiqueta.title = 'Este hallazgo siempre se registra como ' + catalogo.situaciones[fija] + '.';
                    tdSit.appendChild(etiqueta);
                } else {
                    var boton = document.createElement('button');
                    boton.type = 'button';
                    boton.className = 'btn btn-sm text-nowrap ' + (m.situacion === 'P' ? 'btn-danger' : 'btn-primary');
                    boton.textContent = catalogo.situaciones[m.situacion] + ' ⇄'; // flecha de ida y vuelta
                    boton.title = 'Cambiar entre por tratar y tratado';
                    boton.addEventListener('click', function () { modelo.alternarSituacion(k); marcarSucio(); pintarDiente(m.diente); pintarTabla(); });
                    tdSit.appendChild(boton);
                }
                fila.appendChild(tdSit);

                var tdNota = document.createElement('td');
                var nota = document.createElement('input');
                nota.type = 'text';
                nota.className = 'form-control form-control-sm';
                nota.maxLength = catalogo.largoMaximoNota;
                nota.value = m.nota || '';
                nota.setAttribute('aria-label', 'Nota del diente ' + m.diente);
                nota.addEventListener('input', function () { modelo.cambiarNota(k, nota.value); marcarSucio(); pintarDiente(m.diente); });
                tdNota.appendChild(nota);
                fila.appendChild(tdNota);

                var tdQuitar = document.createElement('td');
                tdQuitar.className = 'text-end';
                var quitar = document.createElement('button');
                quitar.type = 'button';
                quitar.className = 'btn btn-sm btn-outline-secondary';
                quitar.textContent = 'Quitar';
                quitar.setAttribute('aria-label', 'Quitar ' + modelo.nombreEstado(m.estado) + ' del diente ' + m.diente);
                quitar.addEventListener('click', function () { modelo.quitar(k); marcarSucio(); pintarDiente(m.diente); pintarTabla(); });
                tdQuitar.appendChild(quitar);
                fila.appendChild(tdQuitar);

                cuerpoTabla.appendChild(fila);
            });
        }

        function actualizarSituacion() {
            var fija = modelo.situacionFija(valor(radiosHerramienta));
            radiosSituacion.forEach(function (r) {
                r.disabled = !!fija;
                if (fija) r.checked = r.value === fija;
            });
        }

        function alPulsar(objetivo) {
            var poligono = objetivo.closest('polygon[data-cara]');
            var g = objetivo.closest('g.odo-diente');
            if (!poligono || !g) return;
            var diente = Number(g.getAttribute('data-diente'));
            var cara = poligono.getAttribute('data-cara');
            var herramienta = valor(radiosHerramienta);
            var situacion = valor(radiosSituacion) || 'P';

            var r = modelo.aplicar(diente, cara, herramienta, situacion, false);
            if (r.resultado === 'confirmar') {
                if (!window.confirm(r.mensaje)) { avisar('Sin cambios.'); return; }
                r = modelo.aplicar(diente, cara, herramienta, situacion, true);
            }
            avisar(r.mensaje);
            if (r.resultado === 'agregada' || r.resultado === 'quitada' || r.resultado === 'cambiada') {
                marcarSucio();
                pintarDiente(diente);
                pintarTabla();
            }
        }

        // Clic y teclado (Enter / Espacio) sobre las caras
        raiz.querySelectorAll('polygon[data-cara]').forEach(function (p) {
            p.setAttribute('tabindex', '0');
            p.setAttribute('role', 'button');
        });
        raiz.addEventListener('click', function (e) { if (e.target.closest && e.target.closest('svg')) alPulsar(e.target); });
        raiz.addEventListener('keydown', function (e) {
            if ((e.key === 'Enter' || e.key === ' ') && e.target.matches && e.target.matches('polygon[data-cara]')) {
                e.preventDefault();
                alPulsar(e.target);
            }
        });

        radiosHerramienta.forEach(function (r) { r.addEventListener('change', actualizarSituacion); });

        radiosDenticion.forEach(function (r) {
            r.addEventListener('change', function () {
                var res = modelo.cambiarDenticion(r.value, false);
                if (res.resultado === 'confirmar') {
                    if (!window.confirm(res.mensaje)) {
                        radiosDenticion.forEach(function (x) { x.checked = x.value === modelo.denticion(); });
                        return;
                    }
                    modelo.cambiarDenticion(r.value, true);
                }
                marcarSucio();
                mostrarDenticion();
                pintarTodo();
            });
        });

        if (observaciones) observaciones.addEventListener('input', function () { sucio = true; });

        if (formulario) {
            formulario.addEventListener('submit', function () {
                campoMarcas.value = modelo.serializar();
                sucio = false;
            });
        }

        window.addEventListener('beforeunload', function (e) {
            if (sucio) { e.preventDefault(); e.returnValue = ''; }
        });

        campoMarcas.value = modelo.serializar();
        actualizarSituacion();
        mostrarDenticion();
        pintarTodo();
        raiz.classList.add('odontograma-editor-listo');
    }

    var api = { crearModelo: crearModelo, iniciarEditor: iniciarEditor };

    if (typeof module !== 'undefined' && module.exports) {
        module.exports = api; // pruebas con Node
    } else {
        global.OdontogramaEditor = api;
        if (typeof document !== 'undefined') {
            var arrancar = function () {
                document.querySelectorAll('[data-odontograma-editor]').forEach(iniciarEditor);
            };
            if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', arrancar);
            else arrancar();
        }
    }
})(typeof window !== 'undefined' ? window : this);
