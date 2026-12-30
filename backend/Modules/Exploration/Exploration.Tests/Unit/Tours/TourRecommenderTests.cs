using Exploration.Domain.Locations;
using Exploration.Domain.Regions;
using Exploration.Domain.SurveyAnswers;
using Exploration.Domain.TourPreferences;
using Exploration.Domain.Tours;
using FluentAssertions;
using Xunit;

namespace Exploration.Tests.Unit.Tours;

public class TourRecommenderTests
{
    private static readonly Guid AuthorId = Guid.NewGuid();
    private static readonly Guid TouristId = Guid.NewGuid();
    private static readonly Guid SurveyId = Guid.NewGuid();
    private static readonly Location Start = new(44.8176, 20.4569);
    private static readonly Location FarFromStart = new(45.2517, 19.8659);

    private readonly TourRecommender _recommender = new(new TourPreferenceMatcher());

    // An easy walking tour about history, made from the survey. Its second key point is far from the first one.
    private static Tour CreateTour(bool isStartVisible = true)
    {
        var tour = new Tour(AuthorId, "Šetnja gradom", "Opis ture.", TourDifficulty.Easy, ["istorija"], SurveyId);
        tour.AddTransportTime(TransportMode.Walking, 60);
        tour.AddKeyPoint("Početak", "Opis tačke.", "/images/tacka.jpg", Start, null, isStartVisible);
        tour.AddKeyPoint("Kraj", "Opis tačke.", "/images/tacka.jpg", FarFromStart, null, true);
        return tour;
    }

    private static TourPreference CreatePreference(Guid touristId, TourDifficulty difficulty)
    {
        return new TourPreference(touristId, new PreferenceCriteria([difficulty], [TransportMode.Walking], ["istorija"]), false);
    }

    private static SurveyAnswer CreateAnswer(Guid touristId, Guid surveyId)
    {
        return new SurveyAnswer(surveyId, touristId, new AnswerChoices([TourDifficulty.Easy], ["istorija"], Start, null));
    }

    private static PreferredRegions CreateRegions(Guid touristId, string name, Location center)
    {
        var regions = new PreferredRegions(touristId);
        regions.AddRegion(name, new RegionArea(center, 3));
        return regions;
    }

    [Fact]
    public void Tourist_with_several_reasons_gets_one_recommendation_with_all_of_them()
    {
        var tour = CreateTour();

        var recommendations = _recommender.Recommend(tour,
            [CreatePreference(TouristId, TourDifficulty.Easy)],
            [CreateAnswer(TouristId, SurveyId)],
            [CreateRegions(TouristId, "Beograd", Start)]);

        recommendations.Should().Equal(new TourRecommendation(TouristId, true, true, "Beograd"));
    }

    [Fact]
    public void One_reason_is_enough_for_a_recommendation_and_a_tourist_without_a_reason_gets_none()
    {
        var tour = CreateTour();
        var matchingTourist = Guid.NewGuid();
        var answeringTourist = Guid.NewGuid();
        var nearbyTourist = Guid.NewGuid();
        var touristWithoutReason = Guid.NewGuid();

        var recommendations = _recommender.Recommend(tour,
            [CreatePreference(matchingTourist, TourDifficulty.Easy), CreatePreference(touristWithoutReason, TourDifficulty.Hard)],
            [CreateAnswer(answeringTourist, SurveyId), CreateAnswer(touristWithoutReason, Guid.NewGuid())],
            [CreateRegions(nearbyTourist, "Beograd", Start), CreateRegions(touristWithoutReason, "Novi Sad", FarFromStart)]);

        recommendations.Should().BeEquivalentTo(
        [
            new TourRecommendation(matchingTourist, true, false, null),
            new TourRecommendation(answeringTourist, false, true, null),
            new TourRecommendation(nearbyTourist, false, false, "Beograd")
        ]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Region_with_the_first_key_point_is_named_even_when_the_key_point_is_hidden(bool isStartVisible)
    {
        var tour = CreateTour(isStartVisible);
        var regions = CreateRegions(TouristId, "Novi Sad", FarFromStart);
        regions.AddRegion("Beograd", new RegionArea(Start, 3));

        var recommendations = _recommender.Recommend(tour, [], [], [regions]);

        recommendations.Should().Equal(new TourRecommendation(TouristId, false, false, "Beograd"));
    }

    [Fact]
    public void Author_gets_no_recommendation_for_their_own_tour()
    {
        var tour = CreateTour();

        var recommendations = _recommender.Recommend(tour,
            [CreatePreference(AuthorId, TourDifficulty.Easy)],
            [CreateAnswer(AuthorId, SurveyId)],
            [CreateRegions(AuthorId, "Beograd", Start)]);

        recommendations.Should().BeEmpty();
    }
}
