using ClinicaDentalDulceNombre.Data;
using ClinicaDentalDulceNombre.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace ClinicaDentalDulceNombre.Controllers
{
    // Controlador para el sistema de ayuda y soporte - Creado por Carlos Rodriguez
    //  Versión inicial con FAQ básico 
    //  Agregado formulario de contacto y búsqueda
    // Público: ayuda, FAQ y contacto con soporte se usan sin iniciar sesión
    [AllowAnonymous]
    public class AyudaADOController : Controller
    {
        private readonly AyudaADORepository _repo;

        // Inicializamos el repositorio para acceder a los datos de ayuda
        public AyudaADOController(AyudaADORepository repo)
        {
            _repo = repo;
        }

        // Página principal de ayuda - muestra las opciones disponibles
        public IActionResult Index()
        {
            return View();
        }

        // Página de preguntas frecuentes - puede filtrar por categoría
        public IActionResult FAQ(string categoria = null)
        {
            List<AyudaFAQ> faqs;

            // Si el usuario seleccionó una categoría, filtramos
            if (!string.IsNullOrEmpty(categoria))
            {
                faqs = _repo.GetFAQsPorCategoria(categoria);
                ViewBag.CategoriaSeleccionada = categoria;
                // Buscamos el nombre bonito de la categoría
                ViewBag.CategoriaDisplay = _repo.GetCategoriasFAQ()
                    .FirstOrDefault(c => c.Valor == categoria)?.Texto ?? categoria;
            }
            else
            {
                // Sin filtro, mostramos todas las FAQs activas
                faqs = _repo.GetFAQActivas();
            }

            // Pasamos las categorías disponibles al dropdown
            ViewBag.Categorias = _repo.GetCategoriasFAQ();
            return View(faqs);
        }

        // Busca en las preguntas frecuentes por palabras clave
        [HttpPost]
        public IActionResult BuscarFAQ(string terminoBusqueda)
        {
            // Validamos que el usuario haya escrito algo
            if (string.IsNullOrWhiteSpace(terminoBusqueda))
            {
                return RedirectToAction(nameof(FAQ));
            }

            // Buscamos en el repositorio
            var resultados = _repo.BuscarEnFAQs(terminoBusqueda);
            ViewBag.TerminoBusqueda = terminoBusqueda;
            ViewBag.Categorias = _repo.GetCategoriasFAQ();
            ViewBag.EsBusqueda = true;

            // Reutilizamos la misma vista de FAQ para mostrar resultados
            return View("FAQ", resultados);
        }

        // Formulario de contacto para soporte técnico
        public IActionResult Contacto()
        {
            // Cargamos los módulos del sistema para el dropdown
            ViewBag.ModulosSistema = _repo.GetModulosSistema();
            return View();
        }

        // Procesa el formulario de contacto
        // El ValidateAntiForgeryToken protege contra ataques CSRF
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Contacto(ContactoSoporte contacto)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    // Intentamos guardar en la base de datos
                    if (_repo.GuardarContactoSoporte(contacto))
                    {
                        TempData["SuccessMessage"] = "✅ Tu mensaje ha sido enviado. Nos pondremos en contacto contigo pronto.";
                        return RedirectToAction(nameof(Contacto));
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "❌ Error al enviar el mensaje. Por favor, inténtalo de nuevo.";
                    }
                }
                else
                {
                    TempData["ErrorMessage"] = "⚠️ Por favor, corrige los errores en el formulario.";
                }
            }
            catch (Exception ex)
            {
                // Logeamos el error para diagnóstico
                Debug.WriteLine($"Error en Contacto POST: {ex.Message}");
                TempData["ErrorMessage"] = $"❌ Error: {ex.Message}";
            }

            // Si hay errores, recargamos los módulos y mostramos el formulario otra vez
            ViewBag.ModulosSistema = _repo.GetModulosSistema();
            return View(contacto);
        }
    }
}