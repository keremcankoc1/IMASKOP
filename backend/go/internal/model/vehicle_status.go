package model

var vehicleTransitions = map[VehicleStatus][]VehicleStatus{
	StatusAvailable:   {StatusReserved, StatusMaintenance},
	StatusReserved:    {StatusEnRoute, StatusAvailable},
	StatusEnRoute:     {StatusInUse, StatusAvailable, StatusMaintenance},
	StatusInUse:       {StatusAvailable, StatusMaintenance},
	StatusMaintenance: {StatusAvailable},
}

func (s VehicleStatus) CanTransitionTo(next VehicleStatus) bool {
	allowed := vehicleTransitions[s]

	for _, target := range allowed {
		if target == next {
			return true
		}
	}
	return false
}

func (s VehicleStatus) IsValid() bool {
	_, ok := vehicleTransitions[s]
	return ok

}
