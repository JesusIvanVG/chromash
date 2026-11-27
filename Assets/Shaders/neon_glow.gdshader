shader_type canvas_item;

uniform vec4 glow_color : source_color = vec4(0.0, 0.8, 1.0, 1.0); // Color del neón del borde
uniform vec4 center_color : source_color = vec4(0.1, 0.1, 0.1, 1.0); // Centro oscuro y sólido del bloque
uniform float border_thickness : hint_range(0.0, 0.5) = 0.08; // Grosor del borde brillante
uniform float glow_intensity : hint_range(1.0, 5.0) = 2.2; // Brillo del neón
uniform float pulse_speed : hint_range(0.0, 10.0) = 4.0; // Velocidad del pulso de neón
uniform float pulse_min_intensity : hint_range(0.5, 1.5) = 0.8; // Intensidad mínima del pulso
uniform float beat_impulse : hint_range(0.0, 1.0) = 0.0; // Impulso rítmico desde AudioManager.OnBeat

uniform bool has_top = false;
uniform bool has_bottom = false;
uniform bool has_left = false;
uniform bool has_right = false;

void fragment() {
    // Calcular la distancia a los bordes del sprite en base a coordenadas UV y vecinos
    float dist_x_left = has_left ? 1.0 : UV.x;
    float dist_x_right = has_right ? 1.0 : 1.0 - UV.x;
    float dist_y_top = has_top ? 1.0 : UV.y;
    float dist_y_bottom = has_bottom ? 1.0 : 1.0 - UV.y;
    
    float min_x = min(dist_x_left, dist_x_right);
    float min_y = min(dist_y_top, dist_y_bottom);
    float min_dist = min(min_x, min_y);
    
    // Si estamos dentro del rango del borde exterior
    if (min_dist < border_thickness) {
        // Generar un decaimiento suave (glow factor) de afuera hacia adentro
        float glow_factor = smoothstep(0.0, border_thickness, min_dist);
        
        // Calcular el pulso de neón senoidal + impulso rítmico del beat
        float pulse = pulse_min_intensity + (1.2 - pulse_min_intensity) * (0.5 + 0.5 * sin(TIME * pulse_speed)) + (beat_impulse * 0.65);
        
        // Brillo más intenso en los límites exteriores, modulado por el pulso
        float intensity = (1.0 - glow_factor) * glow_intensity * pulse;
        vec4 edge_glow = glow_color * intensity;
        
        // Mezclamos el brillo intenso exterior con el centro sólido oscuro
        COLOR = mix(edge_glow, center_color, glow_factor);
    } else {
        // Centro completamente sólido y opaco
        COLOR = center_color;
    }
    
    // Multiplicar el alfa resultante por la transparencia propia de la textura del sprite
    COLOR.a *= texture(TEXTURE, UV).a;
}
