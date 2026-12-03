document.querySelector("#formConfirmarPago")?.addEventListener("submit", (evento) => {
    const formulario = evento.currentTarget;
    const boton = formulario.querySelector('button[type="submit"]');
    if (!boton || boton.disabled) {
        evento.preventDefault();
        return;
    }

    boton.disabled = true;
    boton.textContent = "Procesando pago...";
});
