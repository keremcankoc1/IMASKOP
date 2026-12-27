package service

import (
	"fmt"
	"math/rand/v2"
	"testing"
)

func TestHaversineKm(t *testing.T) {
	lat1 := 41.0082 // Istanbul
	lon1 := 28.9784
	lat2 := 39.9334 // Ankara
	lon2 := 32.8597

	distance := HaversineKm(lat1, lon1, lat2, lon2)

	if distance < 340 || distance > 360 {
		t.Errorf("expected: ~350, observed: %.2f", distance)
	}
}

func TestDispatchSimulation(t *testing.T) {
	rng := rand.New(rand.NewPCG(42, 1024))

	allCaps := []string{"vinc", "4x4", "jenerator"}
	vehicles := make([]DispatchVehicle, 0, 30)

	for i := 0; i < 30; i++ {
		var caps []string
		for _, c := range allCaps {
			if rng.IntN(2) == 1 {
				caps = append(caps, c)
			}
		}
		vehicles = append(vehicles, DispatchVehicle{
			ID:           fmt.Sprintf("V-%d", i+1),
			Lat:          40.9 + rng.Float64()*0.3,
			Lon:          28.6 + rng.Float64()*0.7,
			Capabilities: caps,
			Available:    true,
		})
	}

	var naiveTotalKm float64
	var smartTotalKm float64
	var naiveCount int
	var smartCount int

	t.Logf("%-14s | %-14s | %-8s | %-12s | %-14s", "Naive", "Smart", "Winner", "Gap", "Better")
	// t.Logf("Naive: %f ---- Smart: %f  ----  Smart ---- Gap: %f ---- Better: %%%f
	for i := 0; i < 500; i++ {
		var inc DispatchIncident
		inc.Lat = 40.9 + rng.Float64()*0.3
		inc.Lon = 28.6 + rng.Float64()*0.7
		inc.Urgency = rng.IntN(3) + 1
		for _, c := range allCaps {
			if rng.IntN(2) == 1 {
				inc.RequiredCapabilities = append(inc.RequiredCapabilities, c)
			}
		}

		naiveV := vehicles[rng.IntN(len(vehicles))]
		naiveKm := HaversineKm(naiveV.Lat, naiveV.Lon, inc.Lat, inc.Lon)
		naiveTotalKm += naiveKm

		best, _ := SelectBestVehicle(inc, vehicles)
		bestKm := HaversineKm(best.Lat, best.Lon, inc.Lat, inc.Lon)
		smartTotalKm += bestKm

		if bestKm <= naiveKm {
			t.Logf("Naive: %6.2f  | Smart: %6.2f  | Smart    | Gap: %6.2f  | Better: %%%6.2f", naiveKm, bestKm, naiveKm-bestKm, ((naiveKm-bestKm)/naiveKm)*100)
			smartCount++
		} else {
			t.Logf("Naive: %6.2f  | Smart: %6.2f  | Naive    | Gap: %6.2f  | Better: %%%6.2f", naiveKm, bestKm, bestKm-naiveKm, ((bestKm-naiveKm)/bestKm)*100)
			naiveCount++
		}
	}

	t.Logf("\n\n\n\n")
	t.Logf("Naive vs Smart:\n")
	t.Logf("Naive: %d (%%%.2f)   |   Smart: %d (%%%.2f)", naiveCount, float64(naiveCount)/float64(smartCount+naiveCount)*100, smartCount, float64(smartCount)/float64(smartCount+naiveCount)*100)
	t.Logf("Naive: %.2f km   |   Smart: %.2f km", naiveTotalKm, smartTotalKm)
}
