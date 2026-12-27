package service

import (
	"math/rand/v2"
	"time"
)

type VehiclePositionEvent struct {
	VehicleID string    `json:"vehicle_id"`
	Plate     string    `json:"plate"`
	Status    string    `json:"status"`
	Lat       float64   `json:"latitude"`
	Lon       float64   `json:"longitude"`
	SpeedKmh  float64   `json:"speed_kmh"`
	Timestamp time.Time `json:"timestamp"`
}

type TelemetrySimulator struct {
	vehicles []VehiclePositionEvent
	rng      *rand.Rand
}

func NewTelemetrySimulator() *TelemetrySimulator {
	now := time.Now().UTC()
	return &TelemetrySimulator{
		rng: rand.New(rand.NewPCG(uint64(now.UnixNano()), 42)),
		vehicles: []VehiclePositionEvent{
			{VehicleID: "sim-1", Plate: "34 AFD 001", Status: "EN_ROUTE", Lat: 41.0082, Lon: 28.9784, SpeedKmh: 45, Timestamp: now},
			{VehicleID: "sim-2", Plate: "34 AFD 002", Status: "EN_ROUTE", Lat: 41.0422, Lon: 29.0083, SpeedKmh: 38, Timestamp: now},
			{VehicleID: "sim-3", Plate: "34 AFD 003", Status: "IN_USE", Lat: 40.9909, Lon: 29.0292, SpeedKmh: 15, Timestamp: now},
		},
	}
}

func (t *TelemetrySimulator) Step() []VehiclePositionEvent {
	now := time.Now().UTC()

	for i := range t.vehicles {
		t.vehicles[i].Lat += (t.rng.Float64() - 0.5) * 0.002
		t.vehicles[i].Lon += (t.rng.Float64() - 0.5) * 0.002
		t.vehicles[i].SpeedKmh = 20 + t.rng.Float64()*40
		t.vehicles[i].Timestamp = now
	}

	out := make([]VehiclePositionEvent, len(t.vehicles))
	copy(out, t.vehicles)
	return out
}
