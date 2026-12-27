package model

import "testing"

func TestVehicleStatusTransitions(t *testing.T) {
	available := StatusAvailable.CanTransitionTo(StatusReserved)
	en_route := StatusEnRoute.CanTransitionTo(StatusReserved)

	if !available {
		t.Errorf("Expected %t, observed %t", true, available)
	}
	if en_route {
		t.Errorf("Expected %t, observed %t", false, en_route)
	}
}
