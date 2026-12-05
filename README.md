# EE Calc

EE Calc is a pocket calculator for electrical engineering. It covers DC and AC circuits, conductors and installations, fields, transients, three-phase systems and signals. It is written in C# with Blazor WebAssembly and runs entirely in the browser. So it needs no installation and no server.

**Live version:** https://yannick-korff.github.io/ee-calc/

The app is made for engineers who want a quick and checked number, not a derivation. Every card has its inputs, the results, one line with the formula and a short hint on the assumptions. A chart is added where it helps to read the result.

## Calculators

The table lists the thirty-two calculators in seven groups.

| Group | Calculator | What it calculates |
|---|---|---|
| dc | Ohm's law and power | Any two of U, I, R and P give the other two and the conductance. |
| dc | Series and parallel | Up to six resistors, inductors or capacitors in series or in parallel, the split of a total voltage or current, and the one part missing for a target. |
| dc | Voltage divider | The output of a loaded divider, its source resistance and the power in each resistor, and the pair of standard values for a wanted output. |
| dc | Thévenin and Norton source | An equivalent source from U₀ and R_i, from U₀ and I_k or from two measurements, with the load current, power and efficiency. |
| practice | Conductor resistance and temperature | The resistance of a copper or aluminium conductor at a temperature, and the winding temperature from the cold and warm resistance. |
| practice | AWG and mm² | Diameter in mm, inch and mil, cross-section and resistance per length of an AWG gauge, and the nearest gauge for a cross-section. |
| practice | Voltage drop and cross-section | The voltage drop of a DC, single-phase or three-phase cable with its reactance, the losses, the smallest standard cross-section and the longest cable. |
| practice | Disconnection and fault loop | The fault loop impedance, the fault current and the longest cable for which a B, C or D breaker still trips instantaneously. |
| practice | Motor current from the nameplate | Rated and starting current, input power, torque, synchronous speed and slip of a motor. |
| practice | Rectifier and smoothing capacitor | Peak voltage, ripple and mean voltage behind a half-wave, bridge or center-tap rectifier, the diode ratings and the capacitor for a wanted ripple. |
| practice | Battery runtime | Voltage, capacity and energy of a pack of cells, the runtime at a current or a power, the C-rate and the charge time. |
| practice | LED series resistor | The resistor for one or more LEDs in series, the nearest standard value, the power and its rating. |
| practice | Resistor colour code | The value, tolerance and temperature coefficient from 3 to 6 colour bands, and the bands for a value. |
| practice | Heat sink and junction temperature | The junction temperature through the thermal resistances, the largest power and the heat sink needed. |
| fields | Capacitor geometry | Capacitance, charge, energy and field strength of plates (also with two layers), a coaxial cylinder and a sphere. |
| fields | Magnetic field of conductors and coils | The field of a straight conductor, the force between parallel conductors, and the field of a loop, a solenoid and a toroid. |
| fields | Inductor geometry | The inductance of an air coil, a toroid, a closed core, an A_L value and a straight wire, or the turns for a wanted inductance. |
| fields | Magnetic circuit with air gap | Reluctances, flux, flux density, inductance, energy and gap force of a core with an air gap, or the current for a wanted flux density. |
| fields | Induced voltage and force | Transformer equation, moving conductor, rotating coil, mean voltage from a flux change and the force on a conductor. |
| ac | Complex calculator | Sum, difference, product, quotient and parallel connection of two complex numbers in cartesian or polar form, with a phasor diagram. |
| ac | Impedance of R, L and C | Impedance and admittance of R, L and C in series or in parallel, the equivalent circuits, current and power, and the locus over the frequency. |
| ac | AC power and compensation | P, Q, S, I and cos φ of single-phase and three-phase loads, and the capacitor bank for a target cos φ in star or delta. |
| ac | Resonant circuit | Series and parallel resonance with Q, bandwidth and the −3 dB frequencies, also with a lossy coil, and the impedance over the frequency. Also C or L for a given f₀. |
| ac | RC and RL filter | First-order low-pass and high-pass with an optional load: corner frequency, gain and phase at a frequency, the design with standard values and the Bode plot. |
| transients | RC and RL switching | An RC or RL circuit switched to a DC voltage: time constant, values at a time, time to reach a value, energy and heat. |
| transients | RLC step response | A series RLC circuit switched to a DC voltage: damping, overshoot, rise and settling time and peak current. |
| three-phase | Balanced three-phase load | A star or delta load from its impedance, from the measured current and cos φ or from the active power and cos φ: phase values, line current and power. |
| three-phase | Unbalanced three-phase load | Three different loads as impedances or as rated powers with cos φ, in star with or without neutral or in delta, also with open phases and a neutral impedance: currents, neutral current and star point shift. |
| three-phase | Power transformer | Rated currents, short-circuit impedance, short-circuit current with voltage factor and supply, voltage drop, efficiency and the impedance seen on the primary side. |
| signals | Fourier series | The harmonics of common waveforms, the THD and the sum of the harmonics up to an order. |
| signals | Waveform RMS and form factor | RMS value, rectified mean, mean, form factor and crest factor of common waveforms, and the reading of an average-responding meter. |
| signals | Harmonics and THD | THD_F, THD_R, RMS value and power factor of a distorted current from its spectrum, and the distortion power. |

All results can be copied with a click. The accepted forms of a number are listed under [Conventions](#conventions).

## Navigation

The bar at the top shows the path of the selected card, for example `~/ee-calc/ac/resonance`. Every card has its own link, like `…/ee-calc/#resonance`, which opens the page at that card. The buttons at the top right of each card do the following:

- `link`: Copies the link to the card.
- `share`: Copies a link that also holds all inputs of the card, for example `…/#three-phase?lineVoltage=400&connection=Delta&impedanceForm=Cartesian&impedance=8&impedanceSecond=6`. Whoever opens it sees the same calculation. Every input has a name in the link. A missing or invalid value keeps the default of the card. So a link still works when a card gets a new input.
- `☆`: Pins the card to the top of the page. The pinned cards are saved in the own browser only.

A click into a card or on one of its buttons selects it. The selected card keeps a green border after a link, a jump or the search, and `j`, `l` and the arrow keys go on from it. The address in the browser and the title of the tab always name the selected card, for example `…/#resonance` and "Resonant circuit – EE Calc". The card comes first in the title, because a browser cuts long tab titles off at the right. Scrolling changes neither. A link shared in Teams, Slack or mail gets a preview from the Open Graph tags in `index.html`.

| Key | Action |
|---|---|
| `/` or Ctrl+K | Search the calculators |
| `1` … `7` | Jump to a group: dc, practice, fields, ac, transients, three-phase, signals |
| `j` / `l` | Previous / next card |
| ← ↑ / → ↓ | Previous / next card. In input fields and in the search, the arrow keys keep their usual function. |
| `?` | List of the shortcuts |
| Esc | Close the search or the list |

On touch devices like phones and tablets, a bar at the bottom holds two buttons. They open the search and the groups. The bar has its own background, so no result scrolls under a button and gets hidden.

## Formulas

Each section names what the card calculates, the formula, the symbols, an example and the limits. The examples use the default inputs of the cards, so they can be checked in the app. The bUnit tests check the same numbers.

### Ohm's law and power

Two of the four quantities at one resistor give the other two:

```math
U = R \cdot I, \qquad P = U \cdot I = I^2 R = \frac{U^2}{R}
```

U is the voltage, I the current, R the resistance and P the power. The card also gives the conductance G = 1/R. Example: 12 V and 0.5 A give R = 24 Ω, P = 6 W and G = 41.6667 mS. For AC the values are RMS values of a purely resistive load.

### Series and parallel

Resistors and inductors add in series, and their reciprocals add in parallel. Capacitors behave the other way round:

```math
R_{series} = \sum R_k, \qquad \frac{1}{R_{parallel}} = \sum \frac{1}{R_k}, \qquad \frac{1}{C_{series}} = \sum \frac{1}{C_k}, \qquad C_{parallel} = \sum C_k
```

Example: 100 Ω, 220 Ω and 470 Ω give 790 Ω in series and 59.9768 Ω in parallel. Inductors are taken without mutual coupling. The voltage split of capacitors in series holds for AC and for capacitors charged together from zero. The current split of inductors in parallel holds for AC and for inductors that start without current.

### Voltage divider

R1 lies between U_in and U_out. R2 and the load R_L lie between U_out and ground:

```math
U_{out} = U_{in} \cdot \frac{R_2 \parallel R_L}{R_1 + R_2 \parallel R_L}, \qquad R_i = R_1 \parallel R_2
```

R_i is the source resistance seen from the output. Example: 12 V, R1 = 10 kΩ, R2 = 4.7 kΩ and R_L = 4.7 kΩ give R2 ∥ R_L = 2.35 kΩ and U_out = 2.2834 V. U_in may be negative, for example a −12 V rail. The design part searches the pair of standard values (E6, E12, E24 or E96) whose ratio is closest to the wanted output, without load. The total resistance only sets the cross current. So the pair may lie within a factor of √10 around the entered total. U_in comes from an ideal source with zero internal resistance.

### Thévenin and Norton source

A linear source is U₀ behind R_i, or I_k = U₀/R_i parallel to R_i:

```math
I = \frac{U_0}{R_i + R_L}, \qquad P_{max} = \frac{U_0^2}{4 R_i} \text{ at } R_L = R_i, \qquad \eta = \frac{R_L}{R_i + R_L}
```

Example: U₀ = 12 V, R_i = 2 Ω and R_L = 4 Ω give I = 2 A, P = 16 W and η = 66.7 %. Two load points give R_i = −ΔU/ΔI and U₀ = U₁ + R_i·I₁. The model holds only for a linear source, not for a source with current limiting.

### Conductor resistance and temperature

The resistance follows the resistivity at the conductor temperature:

```math
R = \rho_{20}\,(1 + \alpha_{20}\,(\theta - 20\,°C)) \cdot \frac{l}{A}
```

ρ₂₀ is the resistivity at 20 °C, α₂₀ the temperature coefficient, l the length and A the cross-section. For a line out and back, the card takes 2·l. Copper has ρ₂₀ = 1/58 Ω·mm²/m and α₂₀ = 0.00393 1/K (IEC 60028). Aluminium has 0.028264 Ω·mm²/m and 0.00403 1/K (IEC 60889). Example: 100 m of 2.5 mm² copper at 70 °C have 825.17 mΩ. The resistance method of IEC 60034-1 and IEC 60076-2 gives the winding temperature from the cold and warm resistance:

```math
\theta_2 = \frac{R_2}{R_1}\,(T_0 + \theta_1) - T_0, \qquad T_0 = \frac{1}{\alpha_{20}} - 20\,\text{K}
```

T₀ is about 234.5 K for copper. It is a temperature difference, because it is added to θ₁ in °C. The linear model holds from about −50 °C to 200 °C. Real conductors may have more resistance than ρ·l/A with the nominal cross-section. IEC 60228 allows up to about 12 % more for copper of class 1 and 2 (50 mm²: 0.387 Ω/km against 0.345 Ω/km), 13 % for aluminium and 16 % for flexible copper of class 5.

### AWG and mm²

The American Wire Gauge n gives the diameter of a solid round wire (ASTM B258):

```math
d = 0.127\,\text{mm} \cdot 92^{(36 - n)/39}, \qquad A = \frac{\pi d^2}{4}
```

The gauges 1/0 to 4/0 count as n = 0 to −3. Example: 10 AWG has d = 2.588 mm = 101.9 mil, A = 5.261 mm² and 3.277 Ω/km in copper at 20 °C. US tables give the diameter in mil (1 mil = 0.001 in = 0.0254 mm), as ASTM B258 does. 2.5 mm² lies between 14 AWG (2.08 mm²) and 13 AWG (2.62 mm²), and 13 AWG is the nearest. A stranded wire of the same gauge has about the same cross-section but a larger outer diameter, and a few percent more resistance because its strands are twisted. Cables above 4/0 AWG are given in kcmil (1 kcmil = 0.5067 mm²).

### Voltage drop and cross-section

The voltage drop follows IEC 60364-5-52, Annex G (DIN VDE 0100-520):

```math
\Delta U = k \cdot I \cdot l \cdot \left(\frac{\rho}{A}\cos\varphi + \lambda \sin\varphi\right), \qquad k = 2 \text{ (DC, single-phase)}, \quad k = \sqrt{3} \text{ (three-phase)}
```

ρ is the resistivity at the conductor temperature, λ the reactance per length (about 0.08 mΩ/m for multi-core cables) and l the single length of the cable. At full load the conductor temperature is 70 °C for PVC and 90 °C for XLPE insulation. Instead of ρ at θ, the card can take the fixed ρ of Annex G, 1.25·ρ₂₀ = 0.0225 Ω·mm²/m for copper and 0.036 Ω·mm²/m for aluminium. With the ρ₂₀ and α₂₀ of the conductor card these match about 98 °C and 88 °C. Example: 32 A over 50 m of 6 mm² copper at 70 °C with cos φ = 0.9 on 400 V three-phase give ΔU = 8.672 V, which is 2.168 %. Annex G recommends at most 3 % for lighting and 5 % for other uses behind a public supply, and 6 % and 8 % behind a private supply. The card offers these limits. It does not check the current-carrying capacity or the disconnection.

### Disconnection and fault loop

In a TN system a fault from line to PE at the end of the cable must trip the breaker instantaneously (IEC 60364-4-41). Thus:

```math
Z_s = Z_e + R_L + R_{PE}, \qquad I_{k1} = \frac{c_{min} \cdot U_0}{Z_s} \ge I_a = k \cdot I_n, \qquad l_{max} = \frac{c_{min} \cdot U_0 / I_a - Z_e}{R'_L + R'_{PE}}
```

Z_e is the loop impedance of the supply at the start of the cable, and R_L and R_PE are the resistances of the line and protective conductors at the conductor temperature during the fault. c_min = 0.95 covers the lowest supply voltage (CLC/TR 50480). So the check is stricter than Z_s·I_a ≤ U₀ of IEC 60364-4-41. k is 5, 10 or 20 for the B, C or D curve (IEC 60898-1), and I_n is the rated current. The conductors are taken at 80 °C (Beiblatt 5 to DIN VDE 0100). Example: 30 m of 1.5 mm² copper behind Z_e = 0.3 Ω on 230 V give R_L = R_PE = 0.426 Ω, Z_s = 1.152 Ω and I_k1 = 189.6 A. A B16 breaker needs 80 A, so the cable may be up to 85.6 m long. For C16 it is 37.5 m. The cable reactance is neglected, which holds for the small cross-sections of final circuits. The instantaneous release meets the 0.4 s of final circuits. Distribution circuits and larger final circuits may take up to 5 s (IEC 60364-4-41, table 41.1 and its text), so the check is conservative there. Fuses and RCDs are not covered.

### Motor current from the nameplate

The nameplate gives the rated output P at the shaft. The current follows from the input power P/η:

```math
I_N = \frac{P}{\eta \cdot \sqrt{3} \cdot U \cdot \cos\varphi}, \qquad M = \frac{P}{2\pi n/60}, \qquad s = \frac{n_s - n}{n_s}, \qquad n_s = \frac{60 f}{p}
```

The √3 is left out for single-phase. M is the torque, n the rated speed in 1/min, n_s the synchronous speed and p the number of pole pairs. Example: 11 kW, 400 V, η = 90 % and cos φ = 0.85 give I_N = 20.75 A. At 1460 1/min and 50 Hz the torque is 71.9 N·m, n_s = 1500 1/min and the slip is 2.67 %. A starting current of 7·I_N is 145 A direct-on-line and 48.4 A with star-delta starting. Star-delta needs a motor rated for delta at the mains voltage (400 V Δ). For three-phase, U is the line-to-line voltage. At part load η and cos φ are lower than on the nameplate. So the formula gives the rated current only.

### Rectifier and smoothing capacitor

The capacitor charges to the peak and then supplies the load alone until the next peak:

```math
\hat{U} = \sqrt{2}\,U - n\,U_F, \qquad \Delta U = \frac{I}{f_r \cdot C}, \qquad U_{mean} = \hat{U} - \frac{\Delta U}{2}
```

U is the rated RMS voltage of the winding under load, n the number of diodes in the path (1 or 2) and U_F the forward voltage of one diode. The ripple frequency f_r is f for half-wave and 2f for bridge and center tap. Example: a bridge on 12 V, 50 Hz with 0.7 V diodes, 1 A and 4700 µF gives Û = 15.57 V, ΔU = 2.128 V and U_mean = 14.51 V. For ΔU = 1 V the capacitor needs C = I/(f_r·ΔU) = 10000 µF. The diodes see a reverse voltage of √2·U in a bridge and 2·√2·U otherwise. The capacitor is taken to supply the load for the whole period. So ΔU is a little on the safe side. A small transformer gives noticeably more than its rated voltage at light load, so Û and the reverse voltage are higher there. The diodes and the capacitor carry short current pulses of many times the mean diode current. The winding resistance and the ripple current rating of the capacitor are not included.

### Battery runtime

A pack of s cells in series and p in parallel has:

```math
U = s \cdot U_{cell}, \qquad C = p \cdot C_{cell}, \qquad W = U \cdot C, \qquad t = \frac{C \cdot DoD}{I} = \frac{W \cdot DoD \cdot \eta}{P}
```

DoD is the usable depth of discharge, and η is the efficiency of a converter between the pack and a load given as power. The chemistry sets the nominal cell voltage: 3.6 V for Li-ion, 3.2 V for LiFePO₄, 2 V for lead-acid and 1.2 V for NiMH, or a custom value. Example: 4s2p of 3.6 V, 3 Ah cells give 14.4 V, 6 Ah and 86.4 Wh. With 20 W, η = 90 % and DoD = 80 % the runtime is 3.11 h, which is 3 h 7 min. The pack then delivers 1.54 A, which is 0.26 C. The capacity is taken as constant. So the real runtime is shorter at high currents, in the cold and with ageing. Lead-acid is rated at C/20 and loses capacity already from about 0.2 C. The charge time covers the constant-current phase only. Lead-acid and NiMH also need about 10–40 % more charge than they deliver, and Li-ion needs almost none.

### LED series resistor

The resistor takes the voltage the LEDs leave:

```math
R = \frac{U_s - n \cdot U_F}{I_F}, \qquad P_R = I^2 \cdot R
```

U_s is the supply voltage, n the number of LEDs in the string, U_F the forward voltage and I_F the forward current. Example: 12 V, three LEDs with 3.2 V and 20 mA give R = 120 Ω and P_R = 48 mW. The card takes the next standard value at or above, so the current is at most I_F, and a rating of at least twice the power. U_F is taken as constant, although it rises a little with the current.

### Resistor colour code

The digit bands and the multiplier band give the value (IEC 60062):

```math
R = \text{digits} \cdot 10^{m}, \qquad R_{min,max} = R \cdot (1 \mp \text{tolerance})
```

m is 0 to 9 for black to white, −1 for gold and −2 for silver. Example: brown, black, red, gold is 10·10² Ω = 1 kΩ ± 5 %, so 950–1050 Ω. The 3rd digit, the tolerance and the temperature coefficient (TCR) are optional, because IEC 60062 knows 3, 4, 5 and 6 bands. Without a tolerance band, the tolerance is ±20 %. The TCR band is the 6th band, so it needs three digits and a tolerance band. The card warns about a combination that does not exist. For a value, the card uses two digit bands if they show it exactly and three if not. A TCR band needs three and no tolerance band allows only two. 4.7 kΩ with three digit bands is yellow, violet, black, brown. A value with more digits than the bands can show is rounded, and the card says so. The tolerance and temperature coefficient colours follow IEC 60062:2016. Older tables give grey as ±0.05 % instead of ±0.01 %. The card names the coarsest of E6, E12, E24 and E96 that holds the value, or says that it is in none of them.

### Heat sink and junction temperature

The heat flows from the junction through the case and the heat sink to the ambient like a current through resistors in series:

```math
T_j = T_a + P \cdot (R_{thJC} + R_{thCS} + R_{thSA})
```

T_a is the ambient temperature and P the power loss. R_thJC comes from the data sheet, R_thCS from the pad or paste (about 0.1–1 K/W) and R_thSA from the heat sink. Example: 15 W with 6 K/W in total at 40 °C give T_j = 130 °C. Without a heat sink, R_thJA of the data sheet is the whole path, and the card shows only T_j and the largest power. This is a steady-state calculation. Pulses need the transient thermal impedance of the data sheet.

### Capacitor geometry

The capacitance follows from Gauss's law for each shape:

```math
C_{plate} = \frac{\varepsilon_0 \varepsilon_r A}{d}, \qquad C_{coax} = \frac{2\pi \varepsilon_0 \varepsilon_r l}{\ln(r_a / r_i)}, \qquad C_{sphere} = 4\pi \varepsilon_0 \varepsilon_r \frac{r_i r_a}{r_a - r_i}
```

A is the plate area, d the gap, l the length and r_i and r_a the inner and outer radius. Example: plates of 100 cm² with a 1 mm air gap have 88.54 pF. In two layers, the layer with the lower εr gets the higher field. Edge effects are neglected. So the plates must be large compared to their gap. Air breaks down at about 3 kV/mm in a homogeneous field.

### Magnetic field of conductors and coils

Ampère's law gives the field of a long straight conductor at the distance r:

```math
H = \frac{I}{2\pi r}, \qquad B = \mu_0 \mu_r H, \qquad \frac{F}{l} = \frac{\mu_0 I_1 I_2}{2\pi a}
```

F/l is the force per length between two parallel round conductors at the distance a. The loop, the solenoid and the toroid follow from Biot–Savart and Ampère's law. A long solenoid has H = N·I/l. With its diameter D, the card gives the exact centre field H = N·I/√(l² + D²) of a shorter one. Example: 100 A at 50 mm give H = 318.3 A/m and B = 400 µT in air. Two parallel currents in the same direction attract each other. The µr of a core holds for the closed toroid. An open rod in a solenoid raises B far less.

### Inductor geometry

Every shape gives the inductance L₁ of one turn, and L = L₁·N². The air coil uses Wheeler's formula:

```math
L = \frac{\mu_0 N^2 A}{l + 0.45\,D}
```

A is the cross-section of the coil, l its length and D its mean diameter to the wire centre. Example: D = 20 mm, l = 40 mm and N = 50 give L = 20.14 µH. The formula is accurate to about 1 % for l > 0.4·D. The toroid has a rectangular or a round cross-section. The round one gives L₁ = µ₀·µr·(R − √(R² − a²)) with the mean radius R and the section radius a. The closed core has no gap and a linear µr. The straight wire uses Rosa's formula $`L = \frac{\mu_0 l}{2\pi}\left(\ln\frac{2l}{r} - \frac{3}{4}\right)`$ for uniform current. At high frequencies the skin effect lowers L slightly, because −3/4 becomes −1.

### Magnetic circuit with air gap

The core and the gap are reluctances in series, driven by Θ = N·I:

```math
R_m = \frac{l_{Fe}}{\mu_0 \mu_r A} + \frac{\delta}{\mu_0 A}, \qquad L = \frac{N^2}{R_m}, \qquad F = \frac{B^2 A}{2 \mu_0}
```

l_Fe is the length of the core path, δ the gap and F the force per gap. Example: 200 turns on a core with A = 100 mm², µr = 2000, l_Fe = 100 mm and δ = 0.5 mm give 0.398 MA/Wb in the core, 3.98 MA/Wb in the gap and L = 9.139 mH. So the gap dominates. The core is linear, and fringing at the gap is neglected. µr of electrical steel falls above about 1.5 T, and ferrite saturates at about 0.4 T at 100 °C.

### Induced voltage and force

A sinusoidal flux with the peak B̂ induces the RMS voltage given by the transformer equation:

```math
U = 4.44 \cdot f \cdot N \cdot \hat{B} \cdot A, \qquad u = B \cdot l \cdot v \cdot \sin\alpha, \qquad F = B \cdot I \cdot l \cdot \sin\alpha
```

4.44 is 2π/√2. The transformer equation neglects winding resistance and leakage. For the moving conductor, α is the angle between the motion and the flux density. For the force, it is the angle between the conductor and the flux density. Without an angle, the card uses α = 90°. Example: 50 Hz, 500 turns, 1.2 T and 10 cm² give U = 133.3 V.

### Complex calculator

A complex number has a cartesian and a polar form:

```math
z = a + jb = |z| \angle \varphi, \qquad |z| = \sqrt{a^2 + b^2}, \qquad \varphi = \operatorname{atan2}(b, a), \qquad z_1 \parallel z_2 = \frac{z_1 z_2}{z_1 + z_2}
```

Example: (3 + j4) + 10∠−30° = 11.660 − j1, with |z| = 11.703. Switching the form of an input converts its value. So the card also works as a converter.

### Impedance of R, L and C

The reactances of L and C have opposite signs:

```math
Z = R + j\left(\omega L - \frac{1}{\omega C}\right), \qquad Y = \frac{1}{Z}, \qquad I = \frac{U}{|Z|}
```

Example: 10 Ω, 100 mH and 220 µF in series at 50 Hz give X = 31.42 Ω − 14.47 Ω = 16.95 Ω and |Z| = 19.68 Ω. On 230 V the current is 11.69 A. The series and parallel equivalents have the same Z only at this frequency: $`R_p = |Z|^2/R_s`$, $`X_p = |Z|^2/X_s`$. The parts are ideal.

### AC power and compensation

A capacitor bank takes reactive power off the supply. P stays the same, and the current falls:

```math
S = \sqrt{3}\,U I, \qquad P = S \cos\varphi, \qquad Q_C = P\,(\tan\varphi_1 - \tan\varphi_2), \qquad C_\Delta = \frac{Q_C}{3\,\omega U^2}
```

The √3 and the 3 are left out for single-phase. In delta each capacitor has the line voltage U. In star it has U/√3 and needs three times the capacitance. Example: 100 kW from cos φ = 0.7 to 0.95 need Q_C = 69.15 kvar. On 400 V, 50 Hz that is 458.6 µF per capacitor in delta. The load is balanced and sinusoidal.

### Resonant circuit

The resonance frequency and the characteristic impedance are:

```math
f_0 = \frac{1}{2\pi\sqrt{LC}}, \qquad Z_0 = \sqrt{\frac{L}{C}}, \qquad f_{1,2} = f_0\left(\sqrt{1 + \frac{1}{4Q^2}} \mp \frac{1}{2Q}\right)
```

Q = Z₀/R in series and Q = R/Z₀ in parallel. The −3 dB frequencies f₁ and f₂ are exact for every Q of a series or parallel RLC circuit. Example: 1 mH, 0.1 µF and 10 Ω in series give f₀ = 15.92 kHz, Z₀ = 100 Ω and Q = 10. A parallel circuit with a lossy coil (R in series with L) resonates at $`f_0\sqrt{1 - R^2 C/L}`$ with $`|Z| = (1 + Q^2)R`$. It is converted into the parallel equivalent at f₀, so its corners are approximate below Q = 10. Below Q ≈ 0.64 its |Z| rises less than 3 dB above R, and the card shows no band.

The card also finds the missing part for a given f₀, with the nearest E12 value. Series and parallel RLC need C = 1/(ω₀²·L) or L = 1/(ω₀²·C). For the lossy coil, C = L/((ω₀·L)² + R²). The coil for a given C follows from X_L² − X_L·X_C + R² = 0, and the card takes the root X_L = X_C/2 + √(X_C²/4 − R²), which becomes 1/(ω₀²·C) for R = 0. A coil resistance above X_C/2 = 1/(2·ω₀·C) has no root, so no coil resonates at f₀ with that C. Example: 1 mH and 10 kHz need C = 253.3 nF.

### RC and RL filter

A first-order filter has its corner at the time constant τ = R·C or L/R:

```math
f_c = \frac{1}{2\pi\tau}, \qquad H_{LP} = \frac{1}{1 + j f/f_c}, \qquad H_{HP} = \frac{j f/f_c}{1 + j f/f_c}
```

At f_c the output is 3 dB down and the phase is ±45°. Far from the passband the gain changes by 20 dB per decade. Example: 1 kΩ and 100 nF give f_c = 1.592 kHz. At 10 kHz the low-pass has |H| = 0.1572, which is −16.07 dB at −80.96°. The source is ideal. An optional load R_L across the output replaces R by R ∥ R_L in τ. Where R is the series part (RC low-pass, RL high-pass), the load also lowers the passband gain to K = R_L/(R + R_L). Example: the same low-pass with R_L = 1 kΩ has R ∥ R_L = 500 Ω, f_c = 3.183 kHz and K = 0.5, which is −6.02 dB.

### RC and RL switching

The capacitor voltage and the coil current cannot jump. So they approach the final value x_∞ from their start value x₀:

```math
x(t) = x_\infty + (x_0 - x_\infty)\,e^{-t/\tau}, \qquad \tau = R C \text{ or } \frac{L}{R}
```

The final value is u_C(∞) = U for the capacitor and i_L(∞) = U/R for the coil. After τ the step is 63.2 % complete, and after 5τ it is 99.3 % complete. Example: 10 kΩ and 100 µF switched to 12 V give τ = 1 s and i(0⁺) = 1.2 mA. The capacitor current and the coil voltage jump at t = 0. U = 0 discharges the circuit through R. R then takes the whole stored energy, ½·C·u_C(0)² or ½·L·i_L(0)².

### RLC step response

The capacitor starts at u_C(0), 0 V by default, and the current at zero. The circuit answers the step from u_C(0) to U, and the damping ratio ζ decides the case:

```math
\zeta = \frac{R}{2}\sqrt{\frac{C}{L}}, \qquad \omega_0 = \frac{1}{\sqrt{LC}}, \qquad \text{overshoot} = e^{-\pi\zeta/\sqrt{1 - \zeta^2}}
```

With ζ < 1 the voltage oscillates around U, with ζ = 1 it reaches U fastest without overshoot, and with ζ > 1 it creeps. Overshoot, rise time and the ±2 % band of the settling time refer to the step. Example: ζ = 0.1 gives an overshoot of 72.92 %. Near ζ = 1 the critically damped formula is used, because the overdamped one would divide by the difference of two nearly equal roots. The settling time is exact. The extrema of the oscillation lie at t_k = kπ/ω_d and miss U by overshootᵏ of the step. So u_C enters the band for good between the last extremum outside it and the next one. Example: ζ = 0.6 and ω₀ = 5 rad/s settle after 1.189 s. The envelope estimate $`-\ln\left(0.02\sqrt{1-\zeta^2}\right)/\alpha`$ would give 1.378 s. The settling time is continuous across ζ = 1 and jumps where the overshoot passes 2 %.

### Balanced three-phase load

U is the line-to-line voltage. In star each impedance sees U/√3, and in delta it sees U:

```math
U_{ph} = \frac{U}{\sqrt{3}} \text{ (star)}, \qquad I = \sqrt{3}\,I_{ph} \text{ (delta)}, \qquad S = \sqrt{3}\,U I = 3\,U_{ph} I_{ph}
```

Example: Z = 8 + j6 Ω per phase on 400 V in star give I = 23.09 A and P = 12.8 kW. In delta the same Z takes 38.4 kW, three times as much. The star-delta start of motors uses this. The load can also be given as a measured line current or as the active power, each with cos φ. A measured cos φ = 0 gives a pure reactance. A given P needs cos φ > 0, because I = P/(√3·U·cos φ).

### Unbalanced three-phase load

Without a neutral, or with a neutral of the impedance Z_N, the star point of an unbalanced load shifts (Millman):

```math
\underline{U}_{N'N} = \frac{\underline{U}_{1N}\underline{Y}_1 + \underline{U}_{2N}\underline{Y}_2 + \underline{U}_{3N}\underline{Y}_3}{\underline{Y}_1 + \underline{Y}_2 + \underline{Y}_3 + \underline{Y}_N}
```

Y_k = 1/Z_k are the admittances. Y_N = 0 without neutral, and an ideal neutral (Z_N = 0) holds N' at N. The neutral carries I_N = I₁ + I₂ + I₃ = U_N'N·Y_N. The supply has no internal impedance. Example: 10 Ω in L1, 20 Ω in L2 and L3 open on 400 V without neutral put both impedances in series across U₁₂. So I = 400 V / 30 Ω = 13.33 A, and Z₂ gets 266.7 V instead of 230.9 V. With the neutral connected, I₁ = 230.9 V / 10 Ω = 23.09 A. With 9 Ω in L1 alone and Z_N = 1 Ω, both are in series across U_1N, so I₁ = I_N = 23.09 A and the star point shifts by 23.09 V.

The loads can also be given as rated powers P with cos φ, inductive or capacitive, as on a nameplate or in a load list. A rated power holds at the rated voltage U_r of the load, U/√3 in star and U in delta. With S = P + jQ and Q = ±P·tan φ, the card takes Z = U_r²/S* and shows these impedances. With an ideal neutral or in delta, each load then takes exactly its rated power. Without neutral the star point shifts, so a load can take more or less than rated. Example: 2 kW and 1 kW at cos φ = 0.8 on 400 V with neutral give I₁ = 2 kW / 230.9 V = 8.66 A.

### Power transformer

The simplified equivalent circuit from the short-circuit test, referred to one side and per phase of the equivalent star, is:

```math
Z_k = u_k \frac{U_r^2}{S_r}, \qquad R_k = P_k \frac{U_r^2}{S_r^2}, \qquad X_k = \sqrt{Z_k^2 - R_k^2}, \qquad \eta = \frac{\beta S_r \cos\varphi}{\beta S_r \cos\varphi + P_0 + \beta^2 P_k}
```

u_k is the short-circuit impedance as a fraction (6 % = 0.06), P_k the load losses, P₀ the no-load losses and β = I/I_r the load factor. The load can also be given as S₂ or I₂, which give β = S₂/S_r = I₂/I_2r. P₂ = β·S_r·cos φ is taken at U_2r, as in the textbooks. The current of a bolted fault at the secondary terminals follows IEC 60909-0 without the correction factor K_T:

```math
I_k = \frac{c\,U_{2r}}{\sqrt{3}\,\left|\underline{Z}_Q + \underline{Z}_k\right|}, \qquad Z_Q = c\,\frac{U_{2r}^2}{S_{kQ}}, \qquad X_Q = 0.995\,Z_Q, \qquad R_Q = 0.1\,X_Q
```

The voltage factor c is 1.00, 1.05 or 1.10, and S_kQ is the short-circuit power of the supply. Without S_kQ the supply is stiff (Z_Q = 0), and with c = 1 this is I_k = I_r/u_k. Single-phase leaves out the √3. Example: 630 kVA with 400 V on the secondary side and u_k = 6 % give I₂r = 909.3 A and a short-circuit current of 15.16 kA on the secondary side. Behind a supply of 500 MVA it falls to 14.84 kA. The voltage at the load is solved exactly from $`\underline{U}_{20} = \underline{U}_2 + \underline{Z}_k \underline{I}`$, and a negative ΔU is a rise. An impedance on the secondary side appears on the primary side as $`Z_1 = ü^2 Z_2`$ with the ratio ü = U₁/U₂. So 0.1 Ω behind a 20 kV/400 V transformer appears as 250 Ω.

### Fourier series

A periodic waveform is the sum of its mean and its harmonics:

```math
u(t) = \bar{u} + \sum_{n=1}^{\infty} \left(a_n \cos n\omega t + b_n \sin n\omega t\right), \qquad U_n = \frac{\sqrt{a_n^2 + b_n^2}}{\sqrt{2}}, \qquad THD = \frac{\sqrt{\sum_{n=2}^{H} U_n^2}}{U_1}
```

With H = ∞ the THD uses the exact RMS value U of the waveform, THD = √(U² − ū² − U₁²)/U₁. So it includes all harmonics up to infinity. IEC 61000-2-2 stops at H = 40 and IEEE 519 at H = 50. The card offers both limits, because an analyzer shows these values. For rectified sines, f is the frequency before the rectifier. Example: a square wave with Û = 10 V has Û₁ = 4/π·Û = 12.73 V and THD = √(π²/8 − 1) = 48.34 %. Up to H = 40 the THD is 47.03 %. A triangle has Û₁ = 8/π²·Û = 8.106 V. The coefficients of the dimmed sine are integrated numerically, and all others are closed formulas. At jumps the partial sum overshoots by about 9 % of the jump height (Gibbs phenomenon).

### Waveform RMS and form factor

The RMS value, the rectified mean and the form factor F are:

```math
U = \sqrt{\frac{1}{T}\int_0^T u^2\,dt}, \qquad \overline{|u|} = \frac{1}{T}\int_0^T |u|\,dt, \qquad F = \frac{U}{\overline{|u|}}
```

Example: a half-wave rectified sine with Û = 325 V has U = 162.5 V and F = π/2 = 1.571. An average-responding meter measures the rectified mean and multiplies it by the form factor of a sine, π/(2√2) ≈ 1.1107. So with DC coupling it shows the right RMS value only for waveforms with F = 1.1107, such as the sine and |sin|. With AC coupling a capacitor removes ū, so both meters see only u − ū. The average-responding meter then shows 1.1107·(1/T)·∫|u − ū| dt and the true-RMS meter U~ = √(U² − ū²). For the half-wave rectified sine with Û = 325 V that is 126.6 V against 125.3 V.

### Harmonics and THD

The voltage is taken as a pure sine. So only the fundamental of the current carries active power:

```math
THD_F = \frac{\sqrt{\sum I_n^2}}{I_1}, \qquad THD_R = \frac{\sqrt{\sum I_n^2}}{I}, \qquad \lambda = \frac{I_1}{I}\cos\varphi_1, \qquad D = U\sqrt{I^2 - I_1^2}
```

THD_F relates the harmonics to the fundamental as IEC 61000-2-2 and IEEE 519 define THD, and THD_R relates them to the total RMS value. λ is the power factor and D the distortion power, so S² = P² + Q₁² + D². Q₁ is positive for an inductive and negative for a capacitive fundamental. With the optional maximum demand current I_L the card also shows TDD = √ΣI_n² / I_L of IEEE 519. Orders above 50 give a warning, because the standards stop at 40 or 50. Example: I₁ = 10 A with 3 A, 1.5 A, 0.8 A and 0.4 A of harmonics give THD_F = 34.71 %. With cos φ₁ = 0.98 the power factor is λ = 0.9258.

## Conventions

RF EMC Calc follows the same rules, so both tools look and work alike.

- **Marked results:** A green, bold row with a "›" in front is the answer of the card, for example the needed smoothing capacitor of the rectifier card. A converter like the level converter of RF EMC Calc has no single answer, so nothing is green there. The row that repeats the entered value is muted and tagged "input".
- **Labels:** An input shows its name and, if the hint or a formula of the card uses it, its symbol, for example "Inductance L". A fixed unit follows in brackets, for example "Frequency f (Hz)". If a select box next to the field sets the unit, the label has none. "optional" goes last into the brackets. An index is lowered, as in f<sub>c</sub>. In the code, it is written with "_", as in "Corner f_c", and `SubscriptText` lowers it in labels and result tables. A hint is HTML and uses `<sub>` directly. Error messages are plain text, so they name the quantity in words.
- **Shared links:** The inputs use whole words in camelCase, for example `loadResistance`, and the unit of a field adds `Unit`, as in `frequencyUnit`. A select box stores the name of its option, for example `ThreePhase`. Symbols like `f` or `l` are not used, because they are ambiguous. The app is still in development, so a renamed key has no fallback, and links with the old key lose that value.

All cards use the same conventions, and the AC and three-phase cards repeat them in a short note:

- **Passive sign convention:** Voltage and current of a load point in the same direction. So a load takes positive active power.
- **RMS values:** Voltages and currents of AC are RMS values. Peak values are marked with a hat, for example Û, or named "peak".
- **j** is the imaginary unit.
- **Angles** are in degrees.
- **Phase angle:** φ = φ_u − φ_i. An inductive load has a positive φ, and a capacitive load has a negative φ.
- **Reactive power** is signed: Q > 0 for an inductive load and Q < 0 for a capacitive load. S = U·I* = P + jQ.
- **Complex inputs and results** are given in both forms, cartesian (a + jb) and polar (|z| ∠ φ). The inputs can be switched between both forms.
- **Three-phase:** U is the line-to-line voltage. U_L1N lies at 0°, and the phase sequence is L1, L2, L3.
- **Number input:** A decimal point or a decimal comma, an exponent (`1e-3`) and the typographic minus (−) are accepted. A number may end with an SI prefix: `p`, `n`, `u` or `µ`, `k` or `K`, `M`, `G`. So `10k` is 10·10³ and `4.7u` is 4.7·10⁻⁶. The RKM code printed on parts (IEC 60062) works too: `4k7` is 4.7 k, `4R7` is 4.7 and `2M2` is 2.2 M. The prefix multiplies the number before the unit of the select. So `10k` with the unit kΩ gives 10 MΩ. The letter `m` is not accepted, because in a length field it reads as metre to some users and as milli to others. A percent field accepts a trailing `%`.
- **Units:** A quantity with a wide range has a unit select, and the list holds only the units that occur in practice. For example, an LED current is given in µA, mA or A, and a transformer voltage in V or kV. A capacitance is always shown in pF, nF, µF or F and never in mF, because capacitors are labelled that way (4700 µF).
- **Marked result by mode:** Which row is the answer can depend on the mode. For example, the rectifier card marks the needed capacitance when it is given a wanted ripple.

## Design decisions

### Which calculators

The first version followed the module handbooks of the first three semesters (Grundlagen der Elektrotechnik 1–3) and common formula collections. It was then narrowed to what an engineer calculates again and again in daily work. The core of the lectures stays: Ohm's and Kirchhoff's laws, dividers, equivalent sources, capacitors and inductors, transients, impedance, power, resonance, filters, three-phase systems and the transformer. Fourier series, RMS and THD stay as well, because they are often needed as a number.

The practice group holds what the formula collections and daily work need most often: conductor resistance, AWG, voltage drop, the disconnection condition, motor current, rectifier, battery runtime, LED resistor, colour code and heat sink. The sources were the module handbooks of TU Dortmund, KIT, HAW Hamburg and Universität Duisburg-Essen, the textbooks of Hagmann, Weißgerber and Irwin/Nelms, and the formula collection of Europa-Lehrmittel (Tabellenbuch Elektrotechnik).

### What was left out, and why

- **Nodal and mesh analysis, star-delta transformation, Wheatstone bridge:** These are methods for derivations and exercises. They are rarely needed as a quick number, and a network with more than a few nodes belongs in a circuit simulator.
- **Ideal transformer:** It is part of the power transformer card. Its impedance transfer Z₁ = ü²·Z₂ is an optional input there.
- **Two-ports, Laplace transform, state space, locus construction by hand:** These are methods for derivations. The impedance card draws the locus instead.
- **Operational amplifiers and semiconductors:** They are a subject of their own with many circuit variants.
- **Transmission lines and RF:** They are covered by the sister project [RF EMC Calc](https://github.com/yannick-korff/rf-emc-calc).
- **Short-circuit currents after IEC 60909, current-carrying capacity, selectivity:** They need tables of standards (grouping factors, installation methods, fuse curves) that a short card cannot hold. The fault loop card covers breakers only, because the trip currents of fuses come from time-current curves.
- **Non-linear magnetics (B-H curve, hysteresis):** The magnetic circuit uses a constant µr and warns at the saturation flux density instead.

### How the cards work

- One formula line per card and no derivations, because the users know the theory and want to check the result.
- An optional input, like a load resistor or a check frequency, only adds results. A wrong optional input gives a warning, and the other results stay.
- An invalid input gives a message that says what is wrong and what is allowed. A text that is no number gets its own message and is not reported as "too small". The field with the cursor gets a red frame.
- After an error, the results of the last valid inputs stay on the card, greyed out and labelled "Last valid result". Typing a number passes through invalid states, for example `1e` before `1e3`. Without the old results, the card would jump in height at every such keystroke.
- Each mode of a card keeps its own values. So switching the series card from series to parallel never turns a total voltage of 12 V into a total current of 12 A.
- A result that is not a number or outside the range of a double is never shown. The card names the problem instead. Infinity is shown only where it is the physical answer, like the quality factor of a lossless circuit.
- Inputs below 1e-300 in magnitude are rejected like a typo, because their products and squares would round to zero. Formulas that would lose their precision at extreme values are written in a stable form: the dimmer near 180°, THD with tiny currents, the corners of a strongly damped circuit and the gain far from the filter corner.
- A select between two choices binds to the text "true" or "false". Blazor leaves out an attribute whose value is false. So an option with `value="@false"` would have no value and could not be chosen again. A test switches every select of every card back and forth.
- The first-order filter replaces the RC filter of RF EMC Calc. It also covers RL filters and the phase.

## Project structure

The formulas are separated from the user interface and placed in a class library without any dependencies. So the formulas can be tested without a browser.

```
src/
  EeCalc.Core/            formulas only, no dependencies
    Dc/                   Ohm's law, series and parallel, divider, equivalent sources
    Practice/             conductor materials, wire gauge, voltage drop, fault loop, motor, rectifier, battery,
                          LED resistor, colour code, thermal path
    Fields/               capacitor and inductor geometries, magnetic fields and circuits, induction
    Ac/                   reactance, impedance networks, power, resonance, first-order filter
    Transients/           first-order switching, RLC step response
    ThreePhase/           balanced and unbalanced loads, power transformer
    Signals/              waveforms, Fourier series, harmonics
  EeCalc.Web/             Blazor WebAssembly user interface
    Cards/                one component per calculator
    Charts/               frequency plots, line plots, phasor diagrams, spectra
    Components/           shared parts of the cards: result tables, unit and complex inputs, messages, lowered indices
    Inputs/               reading and formatting numbers, units, complex entries
    Navigation/           catalog of the cards, jumps, links
    Sharing/              the inputs of a card in a shared link
    Layout/, Pages/       page frame, navigation bar, start page
    wwwroot/              own styles, scripts and index.html
tests/
  EeCalc.Core.Tests/      xUnit tests against reference values from textbooks and standards
  EeCalc.Web.Tests/       bUnit tests that render every card
.github/workflows/        runs the tests, then publishes the app to GitHub Pages
```

The folders of EeCalc.Core follow the groups on the page. They all share the namespace `EeCalc.Core`, because a card often needs several groups. In EeCalc.Web every folder is its own namespace. The user interface only reads the inputs, calls the formulas in EeCalc.Core and formats the results.

The look comes from the shared [terminal style](https://github.com/yannick-korff/terminal-style), which RF EMC Calc uses as well. `index.html` loads it from https://yannick-korff.github.io/terminal-style/v1/terminal.css before the own `app.css`. The shared style holds the colors of both themes, the font, the header and footer, the cards, the input fields, the messages and the touch rules. `app.css` only holds what no other app needs, like the masonry layout, the navigation bar, the result tables, the complex inputs and the charts.

On a wide screen, `js/masonry.js` places every card into the column that ends highest. Cards with charts and cards that are at least 900 px high in one column are marked with `isWide` in the catalog. They take two columns, and their content flows in two columns inside.

## Development

The .NET 10 SDK is needed, in the version from `global.json` or a newer patch of it. The app is started locally with:

```bash
dotnet run --project src/EeCalc.Web
```

Without an internet connection the app starts without the shared style, because the style is only loaded from GitHub Pages.

The tests are run with:

```bash
dotnet test EeCalc.slnx
```

The core tests check the formulas against reference values from textbooks, standards and data sheets, each named in a comment. Examples are the resistance of 2.5 mm² copper, the THD of a square wave, √(π²/8 − 1) = 48.34 %, and the longest cable behind a B16 breaker. Edge cases at the limits of the double range are checked against series expansions and limits worked by hand.

The second test project renders every card with bUnit. Each card has a worked example whose expected value was calculated by hand. Generic tests check every card in the catalog:

- The card has no heading of its own, because the page draws it from the catalog.
- Changed inputs come back from a shared link. The greyed results after an error depend on the same round trip, because the card computes them from its saved inputs.
- Hostile values in a link, like `1e400`, `NaN` or `abc`, break no card and show no `NaN` or `Infinity` in a result or a chart.
- Every option of every select can be chosen and chosen back.

A new card is tested this way without writing a new test. Extreme links, like a lossless resonance circuit or a transformer loaded far beyond its rating, are tested the same way.

## Deployment

Every push to the branch main runs the tests. If all tests pass, the app is built and published to GitHub Pages. Pull requests are tested, but not published. The workflow is defined in `.github/workflows/pages.yml`. For the first deployment, GitHub Pages has to be enabled once in the repository under **Settings → Pages → Source: GitHub Actions**.

## Limitations

The calculations are textbook formulas for quick estimates and checks. They do not replace a design to the applicable standards, a circuit simulation or a measurement.

- **Linear and ideal parts:** Resistors, inductors and capacitors are linear and do not depend on temperature or frequency, except where a card says so. Cores have a constant µr.
- **Sinusoidal steady state:** The AC and three-phase cards assume sinusoidal voltages and currents at one frequency. Distorted currents are handled by the harmonics card.
- **Cables:** The voltage drop card checks the drop, not the current-carrying capacity or the short-circuit strength of a cable.
- **Disconnection:** The fault loop card is a design estimate. After the installation the loop impedance has to be measured (IEC 60364-6), because Z_e and the connections are only known then.
- **Motors:** The nameplate values hold at the rated point. At part load the current, η and cos φ differ.
- **Rectifier and battery:** The ripple is a conservative estimate without winding resistance. The battery capacity is constant, without the Peukert effect, temperature and ageing.
- **Transformers:** The short-circuit current assumes a supply with zero impedance and gives an upper limit. The equivalent circuit neglects the magnetizing current for the voltage drop.
- **Field geometries:** The formulas hold for idealized shapes, for example a plate capacitor without fringing fields or a long solenoid. The cards warn where an approximation is outside its range.
- **Thermal:** The heat sink card is a static calculation without transient thermal impedance.

## License

The project is published under the MIT License (see [LICENSE](LICENSE)).
