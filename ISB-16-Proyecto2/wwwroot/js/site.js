document.querySelectorAll("[data-expiracion]").forEach((temporizador) => {
    const fechaExpiracion = new Date(temporizador.dataset.expiracion);
    if (Number.isNaN(fechaExpiracion.getTime())) {
        temporizador.textContent = "Fecha de expiración no válida";
        return;
    }

    const actualizarTemporizador = () => {
        const milisegundosRestantes = fechaExpiracion.getTime() - Date.now();
        if (milisegundosRestantes <= 0) {
            temporizador.textContent = "Tiempo agotado";
            return false;
        }

        const segundosTotales = Math.floor(milisegundosRestantes / 1000);
        const horas = Math.floor(segundosTotales / 3600);
        const minutos = Math.floor((segundosTotales % 3600) / 60);
        const segundos = segundosTotales % 60;
        temporizador.textContent = [horas, minutos, segundos]
            .map((valor) => String(valor).padStart(2, "0"))
            .join(":");
        return true;
    };

    if (actualizarTemporizador()) {
        const intervalo = window.setInterval(() => {
            if (!actualizarTemporizador()) {
                window.clearInterval(intervalo);
            }
        }, 1000);
    }
});
