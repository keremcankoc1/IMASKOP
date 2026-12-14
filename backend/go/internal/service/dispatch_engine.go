package service

import (
	"context"
	"imaskop/internal/model"
	"math"
	"slices"
)

const (
	deg2rad       = math.Pi / 180.0
	earthRadiusKm = 6371.0088
)

func degToRad(degree float64) float64 {
	return degree * deg2rad
}

func HaversineKm(lat1, lon1, lat2, lon2 float64) float64 {
	lat1 = degToRad(lat1)
	lat2 = degToRad(lat2)
	lon1 = degToRad(lon1)
	lon2 = degToRad(lon2)

	latDiff := lat1 - lat2
	lonDiff := lon1 - lon2

	sinDLat := math.Sin(latDiff / 2.0)
	sinDLon := math.Sin(lonDiff / 2.0)

	a := (sinDLat * sinDLat) + math.Cos(lat1)*math.Cos(lat2)*sinDLon*sinDLon
	c := 2 * math.Atan2(math.Sqrt(a), math.Sqrt(math.Max(0, 1-a)))
	distance := earthRadiusKm * c

	return distance
}

type DispatchIncident struct {
	ID                   string
	Lat                  float64
	Lon                  float64
	Urgency              int
	RequiredCapabilities []string
}

type DispatchVehicle struct {
	ID           string
	Lat          float64
	Lon          float64
	Capabilities []string
	Available    bool
}

func ScoreVehicle(inc DispatchIncident, v DispatchVehicle) float64 {
	if !v.Available {
		return 0
	}

	var score float64
	distance := HaversineKm(inc.Lat, inc.Lon, v.Lat, v.Lon)
	distanceScala := 100.0

	if inc.Urgency == 2 {
		distanceScala = 110.0
	} else if inc.Urgency == 3 {
		distanceScala = 120.0
	}

	score += distanceScala / (1 + (distance / 10.0))

	var capabilities int
	var capabilitiesPercent float64

	if len(inc.RequiredCapabilities) == 0 {
		capabilitiesPercent = 0.0
	} else {
		for _, value := range inc.RequiredCapabilities {
			if slices.Contains(v.Capabilities, value) {
				capabilities++
			}
		}
		capabilitiesPercent = float64(capabilities) / float64(len(inc.RequiredCapabilities)) * 100.0
	}
	score += capabilitiesPercent

	return score
}

func SelectBestVehicle(inc DispatchIncident, vehicles []DispatchVehicle) (*DispatchVehicle, float64) {
	var best *DispatchVehicle
	bestScore := 0.0

	for i := range vehicles {
		score := ScoreVehicle(inc, vehicles[i])
		if score > bestScore {
			bestScore = score
			best = &vehicles[i]
		}
	}

	return best, bestScore
}

type RecommendedVehicle struct {
	VehicleID  string  `json:"vehicle_id"`
	DistanceKm float64 `json:"distance_km"`
	Score      float64 `json:"score"`
}

func (s *Service) RecommendVehicles(ctx context.Context, u model.User, requestID string, urgency int) ([]RecommendedVehicle, error) {
	if urgency < 1 || urgency > 3 {
		urgency = 1
	}

	r, err := readRequest(ctx, s.Store.DB, u, requestID, false)
	if err != nil {
		return nil, err
	}

	if r.Status != model.RequestStatusPending && r.Status != model.RequestStatusMatched {
		return nil, Conflict("request_not_open")
	}

	var reqLat, reqLon float64
	if err := s.Store.DB.QueryRowContext(ctx, "SELECT pick_up_lat, pick_up_lon FROM requests WHERE id=$1", requestID).Scan(&reqLat, &reqLon); err != nil {
		return nil, err
	}

	inc := DispatchIncident{ID: requestID, Lat: reqLat, Lon: reqLon, Urgency: urgency}

	rows, err := s.Store.DB.QueryContext(ctx,
		"SELECT id, latitude, longitude FROM vehicles WHERE type=$1 AND status='AVAILABLE' AND latitude IS NOT NULL AND longitude IS NOT NULL",
		r.TypeOfVehicle,
	)

	if err != nil {
		return nil, err
	}
	defer rows.Close()

	results := []RecommendedVehicle{}
	for rows.Next() {
		var vid string
		var vLat float64
		var vLon float64
		if err := rows.Scan(&vid, &vLat, &vLon); err != nil {
			return nil, err
		}

		var vehicle DispatchVehicle
		vehicle.ID = vid
		vehicle.Lat = vLat
		vehicle.Lon = vLon
		vehicle.Available = true

		var dv RecommendedVehicle
		dv.VehicleID = vid
		dv.DistanceKm = HaversineKm(vLat, vLon, reqLat, reqLon)
		dv.Score = ScoreVehicle(inc, vehicle)
		results = append(results, dv)
	}

	if err := rows.Err(); err != nil {
		return nil, err
	}

	slices.SortFunc(results, func(a, b RecommendedVehicle) int {
		if a.Score > b.Score {
			return -1
		} else if a.Score < b.Score {
			return 1
		} else {
			return 0
		}
	})
	return results, nil
}
